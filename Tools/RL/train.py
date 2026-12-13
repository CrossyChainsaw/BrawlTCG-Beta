"""Self-play training for the Brawl TCG bot network.

Loop: the simulator plays games with the current network (rlsim gen), this script learns from the positions
(win chance, TD(lambda) targets) and writes the next network. Everything lands in work/<run>/.

  python train.py --run a --iters 100
"""
import argparse, collections, json, pathlib, shutil, struct, subprocess, time
import numpy as np
import torch
import torch.nn as nn
import torch.nn.functional as F

HERE = pathlib.Path(__file__).parent
MAGIC = 0x4C524254
GROUPS = 6
dev = "cuda" if torch.cuda.is_available() else "cpu"


class Net(nn.Module):
    """Must match NeuralNet.cs."""

    def __init__(self, slots, legend, globs, bag=160, card=32, l1=128, l2=96, t1=256, t2=64):
        super().__init__()
        self.slots, self.legend, self.globs, self.bag_size, self.card_size, self.l2 = slots, legend, globs, bag, card, l2
        self.bag = nn.Parameter(torch.randn(GROUPS * slots, bag) * 0.03)
        self.bag_bias = nn.Parameter(torch.zeros(bag))
        self.cards = nn.Parameter(torch.randn(slots, card) * 0.2)
        self.legend1 = nn.Linear(card + legend + 1, l1)
        self.legend2 = nn.Linear(l1, l2)
        self.trunk1 = nn.Linear(bag + 2 * l2 + globs, t1)
        self.trunk2 = nn.Linear(t1, t2)
        self.out = nn.Linear(t2, 1)
        nn.init.zeros_(self.out.weight)

    def forward(self, b):
        n = b["globals"].shape[0]
        bag = self.bag_bias.expand(n, -1).clone()
        bag = bag.index_add(0, b["sparse_row"], self.bag[b["sparse_index"]] * b["sparse_value"][:, None])
        x = torch.cat([self.cards[b["legend_slot"]], b["legends"], b["legend_mine"][:, None]], 1)
        x = F.relu(self.legend2(F.relu(self.legend1(x)))).float()
        mine = b["legend_mine"][:, None]
        zero = torch.zeros(n, self.l2, device=x.device, dtype=x.dtype)
        a = zero.index_add(0, b["legend_row"], x * mine)
        c = zero.index_add(0, b["legend_row"], x * (1 - mine))
        t = torch.cat([F.relu(bag), a, c, b["globals"]], 1)
        return self.out(F.relu(self.trunk2(F.relu(self.trunk1(t)))))[:, 0]

    def save(self, path):
        half = lambda t: t.detach().float().clamp(-65000, 65000).cpu().numpy().astype("<f2").tobytes()
        with open(path, "wb") as f:
            f.write(struct.pack("<6i", MAGIC, self.slots, self.legend, self.globs, self.bag_size, self.card_size))
            f.write(half(self.bag)); f.write(half(self.bag_bias)); f.write(half(self.cards))
            for l in (self.legend1, self.legend2, self.trunk1, self.trunk2, self.out):
                f.write(struct.pack("<2i", l.in_features, l.out_features)); f.write(half(l.weight)); f.write(half(l.bias))


class Shard:
    """One file of positions, on the GPU."""

    def __init__(self, path):
        raw = np.fromfile(path, dtype=np.uint8)
        n, s, m, slots, legend, globs = np.frombuffer(raw[:24].tobytes(), "<i4")
        at = 24

        def take(count, dtype):
            nonlocal at
            size = int(count) * np.dtype(dtype).itemsize
            v = raw[at:at + size].view(dtype); at += size
            return v
        g = lambda v: torch.from_numpy(np.ascontiguousarray(v)).to(dev)
        self.n, self.dims = int(n), (int(slots), int(legend), int(globs))
        self.sparse_count = g(take(n, "<i4")).long()
        self.legend_count = g(take(n, "<i4")).long()
        self.sparse_index = g(take(s, "<u2").astype("<i2"))
        self.sparse_value = g(take(s, "u1"))
        self.legend_slot = g(take(m, "u1"))
        self.legend_mine = g(take(m, "u1"))
        self.legends = g(take(m * legend, "<f2")).view(-1, int(legend))
        self.globals = g(take(n * globs, "<f2")).view(-1, int(globs))
        self.target = g(take(n, "<f4")); self.outcome = g(take(n, "<f4"))
        for name in ("legends", "globals"):  # a number too big for half precision would ruin the network for good
            v = getattr(self, name); bad = ~torch.isfinite(v)
            if bad.any():
                print(f"warning: {path}: {bad.sum().item()} numbers in {name} are not finite (columns {torch.nonzero(bad.any(0)).flatten().tolist()}), set to 0")
                v[bad] = 0
        self.sparse_start = torch.cumsum(self.sparse_count, 0) - self.sparse_count
        self.legend_start = torch.cumsum(self.legend_count, 0) - self.legend_count

    def batch(self, rows):
        def ragged(start, count):
            c = count[rows]
            row = torch.repeat_interleave(torch.arange(len(rows), device=dev), c)
            first = torch.cumsum(c, 0) - c
            return row, start[rows][row] + torch.arange(len(row), device=dev) - first[row]
        sr, si = ragged(self.sparse_start, self.sparse_count)
        lr, li = ragged(self.legend_start, self.legend_count)
        return dict(sparse_row=sr, sparse_index=self.sparse_index[si].long(), sparse_value=self.sparse_value[si].float(),
                    legend_row=lr, legend_slot=self.legend_slot[li].long(), legend_mine=self.legend_mine[li].float(),
                    legends=self.legends[li].float(), globals=self.globals[rows].float(),
                    target=self.target[rows], outcome=self.outcome[rows])


def sim(*args, quiet=False):
    r = subprocess.run([str(HERE / "work/bin-train/rlsim.exe"), *map(str, args)], capture_output=True, text=True)
    if r.returncode:
        raise RuntimeError(r.stdout[-2000:] + r.stderr[-4000:])
    return r.stdout.strip()


def learn(net, opt, shards, steps, batch, log):
    net.train()
    sizes = np.array([s.n for s in shards], float)
    total = base = 0.0
    for i in range(steps):
        # One shard per step, newer ones a little more often.
        w = sizes * np.linspace(0.6, 1.0, len(shards))
        s = shards[np.random.choice(len(shards), p=w / w.sum())]
        b = s.batch(torch.randint(0, s.n, (batch,), device=dev))
        with torch.autocast(dev, dtype=torch.bfloat16):
            out = net(b)
        loss = F.binary_cross_entropy_with_logits(out.float(), b["target"])
        opt.zero_grad(set_to_none=True)
        loss.backward()
        nn.utils.clip_grad_norm_(net.parameters(), 1.0)
        opt.step()
        with torch.no_grad():
            total += F.binary_cross_entropy_with_logits(out.float(), b["outcome"]).item() if i % 10 == 0 else 0
    return total / max(1, len(range(0, steps, 10)))


@torch.no_grad()
def test(net, shard):
    """How well the network calls the winner on games it hasn't learned from."""
    net.eval()
    loss = right = n = 0
    for at in range(0, min(shard.n, 200_000), 8192):
        b = shard.batch(torch.arange(at, min(shard.n, at + 8192), device=dev))
        out = net(b)
        keep = b["outcome"] != 0.5
        loss += F.binary_cross_entropy_with_logits(out, b["outcome"], reduction="sum").item()
        right += ((out > 0) == (b["outcome"] > 0.5))[keep].sum().item(); n += len(out)
    return loss / n, right / n


def carry_over(saved, ids, legend, globs, log):
    """A saved network for the game as it is now. When cards were added or removed since it was trained, each card
    keeps what was learned about it; new cards start from the average card, removed ones are dropped. A change to the
    legend or global numbers can't be carried over: then train from scratch."""
    w = dict(saved["net"])
    old = saved.get("ids", ids)
    if w["legend1.weight"].shape[1] != w["cards"].shape[1] + legend + 1 or w["trunk1.weight"].shape[1] - w["bag"].shape[1] - 2 * w["legend2.weight"].shape[0] != globs:
        raise SystemExit("The observation changed (legend or global numbers): this network can't be carried over. Train from scratch.")
    if old == ids:
        return w
    where = {c: i for i, c in enumerate(old)}
    new = [c for c in ids if c not in where]
    gone = [c for c in old if c not in set(ids)]
    log(f"carrying the network over: {len(new)} new cards {new}, {len(gone)} removed {gone}")
    slots_old, slots = len(old) + 1, len(ids) + 1
    cards = w["cards"]
    fresh = cards[:-1].mean(0)
    w["cards"] = torch.stack([cards[where[c]] if c in where else fresh for c in ids] + [cards[-1]])
    bag = w["bag"].view(GROUPS, slots_old, -1)
    avg = bag[:, :-1].mean(1)
    w["bag"] = torch.stack([torch.stack([bag[g, where[c]] if c in where else avg[g] * 0.5 for c in ids] + [bag[g, -1]]) for g in range(GROUPS)]).view(GROUPS * slots, -1)
    return w


def main():
    p = argparse.ArgumentParser()
    p.add_argument("--run", default="a"); p.add_argument("--iters", type=int, default=100)
    p.add_argument("--games", type=int, default=12000); p.add_argument("--boot", type=int, default=40000)
    p.add_argument("--window", type=int, default=8); p.add_argument("--batch", type=int, default=4096)
    p.add_argument("--passes", type=float, default=1.5, help="how often each new position is learned from, per iteration")
    p.add_argument("--lr", type=float, default=1e-3); p.add_argument("--lr-end", type=float, default=1.5e-4)
    p.add_argument("--lam", type=float, default=0.85); p.add_argument("--temp", type=float, default=0.2); p.add_argument("--temp-end", type=float, default=0.08)
    p.add_argument("--stall", type=float, default=0.12, help="share of decks that stall under Leaves From the Vine")
    p.add_argument("--short", type=float, default=0.12, help="share of games that start with thin decks (deck-out endgames)")
    p.add_argument("--human", default=str(pathlib.Path.home() / "AppData/LocalLow/CrossyChainsaw/BrawlTCG/BotGames"),
                   help="the player's matches against the Extreme bot, saved by the game: some games start partway through one")
    p.add_argument("--human-share", type=float, default=0.15, help="share of games that start from the player's matches")
    p.add_argument("--search-share", type=float, default=0.0, help="share of games where both sides plan with lookahead (much slower per game)")
    p.add_argument("--plan-weight", type=float, default=0.5, help="how much a planned position learns from what the lookahead expected, next to the outcome")
    p.add_argument("--eval-every", type=int, default=5); p.add_argument("--init", help="checkpoint (.pt) to start from")
    p.add_argument("--check-every", type=int, default=10, help="early stopping: how often the network plays its older self")
    p.add_argument("--look-back", type=int, default=20, help="how many iterations older that self is")
    p.add_argument("--min-gain", type=float, default=52.0, help="win %% against it that still counts as progress")
    p.add_argument("--patience", type=int, default=2, help="checks in a row without progress before finishing")
    p.add_argument("--finish", type=int, default=12, help="last iterations at the lowest learning rate, once progress stops")
    a = p.parse_args()
    out = HERE / "work" / a.run; out.mkdir(parents=True, exist_ok=True)
    logf = open(out / "log.txt", "a", buffering=1)

    def log(s):
        line = time.strftime("%H:%M:%S ") + s
        print(line, flush=True); logf.write(line + "\n")

    info = sim("info").splitlines()
    slots, legend, globs, groups = map(int, info[0].split())
    ids = [int(x) for x in info[1].split(",")]
    assert groups == GROUPS and len(ids) == slots - 1
    net = Net(slots, legend, globs).to(dev)
    opt = torch.optim.AdamW(net.parameters(), lr=a.lr, weight_decay=1e-4)
    state, start = out / "state.pt", 0
    shards = collections.deque(maxlen=a.window)
    if state.exists() or a.init:
        s = torch.load(state if state.exists() else a.init, map_location=dev)
        net.load_state_dict(carry_over(s, ids, legend, globs, log))
        if state.exists(): opt.load_state_dict(s["opt"]); start = s["iter"]
        else: start = 0
        log(f"continuing from iteration {start}")
        for i in range(max(0, start - a.window + 1), start + 1):
            f = out / f"data{i}.bin"
            if f.exists() and i > 0: shards.append(Shard(f))
    if a.init and not state.exists():
        net.save(out / "net0.bin")
        torch.save(dict(net=net.state_dict(), opt=opt.state_dict(), iter=0, ids=ids), state)
    elif not state.exists():
        boot = out / "data0.bin"
        if not boot.exists(): log("boot: " + sim("boot", "--games", a.boot, "--out", boot, "--seed", 1, "--keep", 0.3))
        s = Shard(boot)
        steps = int(4 * s.n / a.batch)
        loss = learn(net, opt, [s], steps, a.batch, log)
        log(f"boot learned: {s.n} positions, {steps} steps, outcome loss {loss:.4f}")
        net.save(out / "net0.bin"); torch.save(dict(net=net.state_dict(), opt=opt.state_dict(), iter=0, ids=ids), state)
        del s; torch.cuda.empty_cache()
    # Early stopping. The loss says little in self-play (the opponent improves too), so strength decides: no clear wins
    # against an older self means a plateau. Then a short finish at the lowest learning rate, which usually still gains.
    stop_file = out / "stopping.json"
    stopping = json.loads(stop_file.read_text()) if stop_file.exists() else dict(flat=0, end=None)
    for it in range(start + 1, a.iters + 1):
        if stopping["end"] is not None and it > stopping["end"]:
            log(f"stopped early after iteration {it - 1}")
            break
        t0 = time.time()
        part = 1.0 if stopping["end"] is not None else min(1.0, it / a.iters)
        for g in opt.param_groups: g["lr"] = a.lr * (a.lr_end / a.lr) ** part
        temp = a.temp * (a.temp_end / a.temp) ** part
        data = out / f"data{it}.bin"
        past = [str(out / f"net{i}.bin") for i in sorted({it - 4, it - 10, it - 20, it - 40, (it // 2)}) if 0 <= i < it - 1 and (out / f"net{i}.bin").exists()]
        info = sim("gen", "--net", out / f"net{it - 1}.bin", "--games", a.games, "--out", data, "--seed", 1000 + it,
                   "--temp", f"{temp:.4f}", "--lambda", a.lam, "--past", ";".join(past),
                   "--stall", a.stall, "--short", a.short, "--human", a.human, "--humanshare", a.human_share,
                   "--searchshare", a.search_share, "--planweight", a.plan_weight)
        t1 = time.time()
        shard = Shard(data)
        fresh_loss, fresh_right = test(net, shard)
        shards.append(shard)
        old = out / f"data{it - a.window}.bin"
        if old.exists(): old.unlink()
        loss = learn(net, opt, list(shards), int(a.passes * shard.n / a.batch) + 1, a.batch, log)
        net.save(out / f"net{it}.bin")
        torch.save(dict(net=net.state_dict(), opt=opt.state_dict(), iter=it, ids=ids), state)
        log(f"[{it}] {info} | unseen games: loss {fresh_loss:.4f}, calls {100 * fresh_right:.1f}% | play {t1 - t0:.0f}s learn {time.time() - t1:.0f}s")
        older = out / f"net{it - a.look_back}.bin"
        if stopping["end"] is None and it % a.check_every == 0 and it >= 2 * a.look_back and older.exists():
            r = sim("duel", "--a", f"net:{out / f'net{it}.bin'}", "--b", f"net:{older}", "--pairs", 1500, "--seed", it).splitlines()[0]
            gain = float(r.split(".bin: ")[1].split("%")[0])
            stopping["flat"] = 0 if gain >= a.min_gain else stopping["flat"] + 1
            log(f"   against itself {a.look_back} iterations ago: {gain:.1f}%" + (f" (no clear progress, {stopping['flat']}/{a.patience})" if stopping["flat"] else ""))
            if stopping["flat"] >= a.patience:
                stopping["end"] = it + a.finish
                log(f"   progress has stopped: finishing at iteration {stopping['end']}")
            stop_file.write_text(json.dumps(stopping))
        if it % a.eval_every == 0:
            me = f"net:{out / f'net{it}.bin'}"
            log("   " + sim("duel", "--a", me, "--b", "Normal", "--pairs", 400).splitlines()[0].split(" vs ", 1)[1])
            if it % (4 * a.eval_every) == 0:
                log("   " + sim("duel", "--a", me, "--b", "Hard", "--pairs", 100).splitlines()[0].split(" vs ", 1)[1])


if __name__ == "__main__":
    main()
