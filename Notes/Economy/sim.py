# Seeded money sim. Reads economy.csv. Standard library only.
import csv
import os
import random

SEED = 1
CAREERS = 1000
HOURS = 20
MINUTES = HOURS * 60
DAY_MIN = 48.0
GAME_HOUR_MIN = DAY_MIN / 24.0
MISSION_PAY = 5
PAYBACK_DAYS = 12.0
STREAK_STEP = 2
STREAK_CAP = 10

HERE = os.path.dirname(os.path.abspath(__file__))
CSV_PATH = os.path.join(HERE, "economy.csv")


def load_rows():
    with open(CSV_PATH, newline="", encoding="utf-8") as f:
        return list(csv.DictReader(f))


def num(text):
    try:
        return float(text)
    except (TypeError, ValueError):
        return None


def row_map(rows):
    return {r["name"]: r for r in rows}


# Mission order by rank. Pay is the CSV most (cargo 1). Minutes stay "not found" when the CSV says so.
MISSIONS = [
    ("mission overdue", 1, 0, None, True),
    ("mission couch", 2, 0, None, True),
    ("mission slice", 3, 12, None, True),
    ("mission leaves", 4, 0, "mission overdue", True),
    ("mission railtrail", 5, 4, None, False),
    ("mission gameday", 6, 24, None, True),
    ("mission squash", 7, 24, "mission overdue", True),
    ("mission shine", 8, 0, None, True),
    ("mission stuck", 9, 0, None, True),
    ("mission professor", 10, 0, None, True),
    ("mission rides", 11, 6, None, True),
    ("mission shortcut", 12, 6, None, True),
    ("mission nightbus", 13, 0, None, False),
    ("mission gourd", 14, 0, "mission squash", True),
    ("mission hunt", 15, 0, None, True),
    ("mission longtable", 16, 0, None, True),
]

HOMES = [
    ("home Kettle Rooms", 1500),
    ("home Churchill Loft", 8000),
    ("home Mill Porch", 22000),
    ("home Russell Cottage", 48000),
    ("home Triangle House", 95000),
    ("home East Field Farmhouse", 180000),
    ("shop home Lincoln", 2500),
    ("shop home Fearing", 8000),
    ("shop home Hobart", 18000),
    ("shop home Cherry", 45000),
]

def day_pay(price):
    return int(round(price / PAYBACK_DAYS))


BUSINESSES = [
    ("business Basin Street Wash", 8000, day_pay(8000)),
    ("business Spoke and Bell", 18000, day_pay(18000)),
    ("business Willow Oven", 28000, day_pay(28000)),
    ("business South Acre Stand", 65000, day_pay(65000)),
    ("business Needle and Sleeve", 42000, day_pay(42000)),
    ("business Pine Drum Laundry", 95000, day_pay(95000)),
    ("business Hadley Wheel School", 150000, day_pay(150000)),
    ("business Bolt Yard", 250000, day_pay(250000)),
]


def mission_minutes(rows, name):
    raw = rows[name]["minutes"]
    if raw.startswith("not found"):
        return None
    token = raw.split()[0]
    return num(token)


def mission_pay(rows, name):
    return int(float(rows[name]["most"])) * MISSION_PAY


class Career:
    def __init__(self, rows, kind, rng):
        self.rows = rows
        self.kind = kind
        self.rng = rng
        self.cash = 0
        self.t = 0.0
        self.done = {}
        self.when = {}
        self.owned = set()
        self.streak = 0
        self.hour_cash = [0] * (HOURS + 1)
        self.afford = {}
        self.note_hour()

    def note_hour(self):
        h = int(self.t // 60)
        if h > HOURS:
            h = HOURS
        for i in range(h + 1):
            if self.hour_cash[i] == 0 and i > 0:
                self.hour_cash[i] = self.cash
        self.hour_cash[h] = self.cash
        for name, price in HOMES + [(b[0], b[1]) for b in BUSINESSES]:
            if name not in self.afford and self.cash >= price:
                self.afford[name] = self.t / 60.0

    def add_time(self, minutes):
        if minutes is None:
            minutes = 0.0
        end = min(MINUTES, self.t + minutes)
        # Day wraps pay owned businesses once per 48 real minutes.
        while self.t < end:
            step = min(end - self.t, 1.0)
            before_day = int(self.t // DAY_MIN)
            self.t += step
            after_day = int(self.t // DAY_MIN)
            if after_day > before_day:
                for name, price, day in BUSINESSES:
                    if name in self.owned:
                        self.cash += day
            self.note_hour()
        self.note_hour()

    def finishes(self):
        return sum(1 for v in self.done.values() if v > 0)

    def can_mission(self, name, again, need, offered):
        if not offered:
            return False
        if need and self.done.get(need, 0) == 0:
            return False
        if name == "mission longtable" and self.finishes() < 12:
            return False
        n = self.done.get(name, 0)
        if n == 0:
            return True
        if again is None or again <= 0:
            return False
        # Repeat only when the CSV gives a duration. A missing duration would
        # otherwise repeat in zero minutes.
        if mission_minutes(self.rows, name) is None:
            return False
        elapsed_game_h = (self.t - self.when[name]) / GAME_HOUR_MIN
        return elapsed_game_h >= again

    def do_mission(self, name):
        pay = mission_pay(self.rows, name)
        self.cash += pay
        self.done[name] = self.done.get(name, 0) + 1
        self.when[name] = self.t
        self.add_time(mission_minutes(self.rows, name))

    def fare_minutes(self):
        # Mean of the CSV distance span, at default 25 mph * 0.44704 * 0.78.
        metres = (400.0 + 1760.0) / 2.0
        pace = max(6.0, 25.0 * 0.44704 * 0.78)
        return metres / pace / 60.0

    def do_fare(self):
        early = 1.0
        tip = int(round(6 + 10 * early + 8))
        steps = self.streak if self.streak < STREAK_CAP else STREAK_CAP
        pay = 22 + tip + steps * STREAK_STEP
        self.cash += pay
        self.streak += 1
        self.add_time(self.fare_minutes())

    def buy_businesses(self):
        changed = True
        while changed:
            changed = False
            for name, price, day in BUSINESSES:
                if name not in self.owned and self.cash >= price:
                    self.cash -= price
                    self.owned.add(name)
                    changed = True
                    self.note_hour()

    def run(self):
        while self.t < MINUTES:
            if self.kind == "best":
                self.do_fare()
                continue
            progressed = False
            for name, rank, again, need, offered in MISSIONS:
                if self.can_mission(name, again, need, offered):
                    self.do_mission(name)
                    progressed = True
                    if self.kind == "mix":
                        self.buy_businesses()
                    break
            if progressed:
                continue
            if self.kind == "mix":
                self.do_fare()
                self.buy_businesses()
                continue
            # Story only: wait for the next repeat cooldown, else stop.
            wait = None
            for name, rank, again, need, offered in MISSIONS:
                if not offered or again <= 0:
                    continue
                if self.done.get(name, 0) == 0:
                    continue
                if mission_minutes(self.rows, name) is None:
                    continue
                left = again * GAME_HOUR_MIN - (self.t - self.when[name])
                if left > 0 and (wait is None or left < wait):
                    wait = left
            if wait is None:
                self.add_time(MINUTES - self.t)
                break
            self.add_time(wait)
        for i in range(HOURS + 1):
            if i > 0 and self.hour_cash[i] == 0:
                self.hour_cash[i] = self.cash
        self.hour_cash[HOURS] = self.cash
        return self


def median(vals):
    s = sorted(vals)
    n = len(s)
    if n == 0:
        return None
    if n % 2:
        return s[n // 2]
    return 0.5 * (s[n // 2 - 1] + s[n // 2])


def fmt_hour(v):
    if v is None:
        return "never"
    return "%.2f" % v


def main():
    rows = row_map(load_rows())
    kinds = ("story", "mix", "best")
    results = {k: [] for k in kinds}
    for kind in kinds:
        for i in range(CAREERS):
            rng = random.Random(SEED + i * 17 + (0 if kind == "story" else 1 if kind == "mix" else 2))
            results[kind].append(Career(rows, kind, rng).run())

    print("careers", CAREERS, "hours", HOURS, "seed", SEED)
    print("cash over time (median)")
    print("hour story mix best")
    for h in range(HOURS + 1):
        vals = []
        for kind in kinds:
            vals.append(int(median([c.hour_cash[h] for c in results[kind]])))
        print("%d %d %d %d" % (h, vals[0], vals[1], vals[2]))

    print("afford hour (median play hour, never if cash stays short)")
    for name, price in HOMES + [(b[0], b[1]) for b in BUSINESSES]:
        bits = [name, str(price)]
        for kind in kinds:
            hours = [c.afford.get(name) for c in results[kind]]
            reached = [h for h in hours if h is not None]
            if len(reached) < CAREERS / 2:
                bits.append("never")
            else:
                bits.append(fmt_hour(median(reached)))
        print(" ".join(bits))

    # Best earner per minute among rows with a numeric minute and a numeric most.
    best_name = None
    best_rate = None
    for r in load_rows():
        if r["kind"] != "earn":
            continue
        most = num(r["most"])
        minutes = None
        raw = r["minutes"]
        if raw and not raw.startswith("not found"):
            minutes = num(raw.split()[0])
        if most is None or minutes is None or minutes <= 0:
            continue
        if r["name"].startswith("mission "):
            most *= MISSION_PAY
        if r["name"] in ("business day pay", "business wash day"):
            most = day_pay(8000) if r["name"] == "business wash day" else day_pay(250000)
        rate = most / minutes
        if best_rate is None or rate > best_rate:
            best_rate = rate
            best_name = r["name"]
    # Taxi streak has no cap, so its rate is not a fixed CSV most.
    fare_min = (400.0 + 1760.0) / 2.0 / max(6.0, 25.0 * 0.44704 * 0.78) / 60.0
    print("best earner per minute from csv rows with a time:", best_name, "%.2f" % best_rate)
    print("taxi streak 0 perfect fare:", "%.2f" % (46.0 / fare_min), "per minute; streak adds", STREAK_STEP, "per fare, at most", STREAK_CAP, "steps")
    print("wash day pay per minute:", "%.2f" % (day_pay(8000) / DAY_MIN))

    print("loops")
    print("taxi and supper streak: pay = base + tip + min(streak,10)*2, Side15Jobs.cs")
    print("business day pay is price/12, till holds one day, sleep pays at most once per game day")
    print("fight drops 5..25, Street13.cs")
    print("races: last place 0 when more than one racer; full prize once per game day, then a quarter")
    print("mission pay is JSON cash and tip times", MISSION_PAY)

    def first_hour(career, names):
        hours = [career.afford.get(name) for name in names]
        reached = [h for h in hours if h is not None]
        return min(reached) if reached else None

    def all_hour(career, names):
        hours = [career.afford.get(name) for name in names]
        if any(h is None for h in hours):
            return None
        return max(hours)

    home_names = [h[0] for h in HOMES]
    biz_names = [b[0] for b in BUSINESSES]
    all_names = home_names + biz_names
    print("hours until first home / first business / everything (median)")
    print("player first_home first_business everything")
    for kind in kinds:
        homes = [first_hour(c, home_names) for c in results[kind]]
        biz = [first_hour(c, biz_names) for c in results[kind]]
        every = [all_hour(c, all_names) for c in results[kind]]
        def med_or_never(vals):
            reached = [h for h in vals if h is not None]
            if len(reached) < CAREERS / 2:
                return "never"
            return fmt_hour(median(reached))
        print(kind, med_or_never(homes), med_or_never(biz), med_or_never(every))


if __name__ == "__main__":
    main()
