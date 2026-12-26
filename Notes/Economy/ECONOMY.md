# Amherst money audit

Numbers below are from the cited lines. A missing duration is written not found. The sim treats 20 hours as 1200 real minutes. One game day is 48 real minutes (DayCycle.cs:17). Start cash is 0 (Street13.cs:16).

Mission cash and tip are read once in Book.cs and multiplied by MissionPay13=5. JSON files are unchanged. PaybackDays is 12. Taxi and supper add streak*2, and the bonus counts at most 10 streak steps. Race last place pays 0 when more than one racer is in the race. The same race pays its place prize in full once per game day, then a quarter. Fight drops are 5..25. A business till still holds at most one day, and a midnight cross pays that day once. Home prices are unchanged.

## Hours until first home / first business / everything

Median play hour over 1000 careers, seed 1, 20 hour cap. First home is the earliest of the Homes16 and shop homes. First business is Basin Street Wash at 8000. Everything means every home and every business in the sim lists. "never" means fewer than half the careers reached it inside 20 hours.

Before (PaybackDays 1.875, mission pay as written, taxi streak*4 with no cap):

| player | first home | first business | everything |
| story | 2.25 | never | never |
| mix | 2.25 | 6.71 | 16.01 |
| best | 0.64 | 1.84 | 11.79 |

After (MissionPay13=5, PaybackDays 12, streak step 2 capped at 10):

| player | first home | first business | everything |
| story | 0.47 | 2.33 | never |
| mix | 0.47 | 2.33 | never |
| best | 0.84 | 4.22 | never |

The sim best player repeats capped taxi fares. After the change that player is slower than the mixed player on every row, so the taxi exploit is not twice as fast as mix. No further value is proposed from this table.

Over 150 hours instead of 20 (100 careers): the mixed player owns everything after 41.6 hours, the best exploit (taxi only) after 130 hours, the story player never. One home and one business come after .47 and 2.33 hours.

A race pays its full prize once per game day. A better place later the same day is topped up to that prize, a repeat pays a quarter.

## Five worst imbalances, before the change

1. Business day pay dwarfs story pay. Wash day pay was round(8000/1.875)=4267 (Homes16Places.cs:49, Homes16Places.cs:95). The whole first story pass that can actually start paid at most 1210 if every tipped job kept cargo 1, and railtrail and nightbus cannot start (Missions13.cs:45). One wash day was more than that whole pass.
2. Taxi and supper streaks had no cap. Pay was base + tip + streak*4 (Side15Jobs.cs:139). A clean fare started at 46 and rose by 4 each fare.
3. Homes and businesses sat far above mission cash. East Field Farmhouse is 180000 and Bolt Yard is 250000 (Homes16Places.cs:46, Homes16Places.cs:63). Long Table, the largest story pay, was 200 (longtable.json:4).
4. Two home lists overlap in role and not in price. Homes16 starts at 1500 (Homes16Places.cs:36). Shops15 homes are 2500, 8000, 18000, 45000, and the last two pay rent 40 and 90 (Shops15Places.cs:50-53).
5. Fight drops paid 5 to 60 with no daily cap (Street13Fight.cs:201, Street13.cs:16). A story favour paid 25 to 50 (overdue.json:4).

## Values now in the game

| item | old | new | where |
| MissionPay13 | 1 | 5 | Book.cs, applied when cash and tip are read |
| PaybackDays | 1.875 | 12 | Homes16Places.cs |
| wash day pay | 4267 | 667 | round(8000/12) |
| taxi streak step | 4 | 2 | Side15Jobs.cs |
| taxi streak cap | none | 10 | Side15Jobs.cs |
| fight drop | 5..60 | 5..25 | Street13.cs |
| race last place | 20 | 0 if more than one racer | Side15Races.cs |
| race repeat same day | full again | quarter | Side15Races.cs |
| business midnight pay | wrap could add again | once per game day | Homes16.cs |
| home prices | unchanged | unchanged | Homes16Places.cs |

## Dialogue that names a sum of money

These lines are unchanged. Mission pay on the done card comes from the scaled engine sum, not from these sentences.

- gourd.json, Bram, deal: "The sign said \"pumpkins, take one, pay in the tin\". I took one. I paid four dollars in the tin."

Lines that mention money or pay without a numeric sum: leaves.json ending, Wilma, "Here is your money, dear, and your free calendar."; gameday.json ending, Pim, "here, i sold your space to the canoe man. half is yours."; overdue.json, Hattie, "I worked out the fine once. Then I had to sit down."; shortcut.json, Jasper, "Indicating is free, and it feels wonderful."

## What the sim does

1000 careers, seed 1, three players. Story plays offered missions and repeats only when a duration is known. Mix adds fares and buys businesses. Best repeats taxi only. Missions with time not found are done once and add 0 minutes, so story hours are a lower bound. Railtrail and nightbus stay closed. Mission pay in the sim is the CSV most times 5. Business day pay is round(price/12).

## Could not check

Live road lengths for races, fares, and missions. Actual cargo after play. Market prices after the random walk. Whether sleep always lands the hour wrap on the next Homes16 tick. Mission minutes for overdue, shine, stuck, rides, and shortcut. Race duration. Car top speed: Handling.cs:139 fades torque at 47, which is not a posted top speed. Fight and race loops were not timed in play, so a knockdown farm or a short race repeat is outside the table.

## Lines rechecked

Street13.cs:16 start cash 0 and drop 5..25. Street13.cs clinic share and fine 100. Side15Jobs.cs streak pay step 2, cap 10. Homes16Places.cs PaybackDays 12. Homes16Places.cs wash 8000. Homes16.cs day wrap pays once per game day. DayCycle.cs:17 48 minutes. Missions13.cs bus and bicycle removed. Book.cs MissionPay13=5 on cash and tip. Engine.cs cash plus tip times cargo, using the scaled book values. overdue.json cash 25 tip 25. longtable.json cash 200. Side15Races.cs prizes. Side15Races.cs place pay, last place 0, quarter after the first finish that day. Street13Fight.cs drop amount. Shops15Places.cs Cherry 45000 rent 90.
