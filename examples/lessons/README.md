# Lessons of Dr. Ting

Eighteen short lessons of Forth by Dr. C. H. Ting, the author of many
eForths, as kept in the eForth of chochain
([github.com/chochain/eforth](https://github.com/chochain/eforth),
`tests/demo`, MIT license, see [NOTICE](../../NOTICE)). They are
written here in standard Forth: `do loop` for the `for next` of eForth,
`cells +` for its `th`. Each file runs its example when loaded.

```sh
lugforth examples/lessons/04_loops.fs
lugforth examples/lessons/lessons_tests.fs   # all of them, standard words only; PASS at the end
```

| file | what |
|---|---|
| `01_hello.fs` | the universal greeting |
| `02_f.fs` | a big F drawn by words |
| `03_fig.fs` | FIG, the Forth Interest Group, in big letters |
| `04_loops.fs` | rectangle, parallelogram and triangle of asterisks |
| `05_text.fs` | the poem "the theory that Jack built" (`poem`) |
| `06_help.fs` | a help system that answers your problems: `help-me`, then `job`, `money`... (reads a key) |
| `07_money.fs` | money exchange (the rates of 2021) |
| `08_temperature.fs` | Fahrenheit and Celsius |
| `09_weather.fs` | `if else then`: too cold, about right, too hot |
| `10_multiply.fs` | the multiplication table |
| `11_calendar.fs` | the weeks of a month, from 1950 to 2099: `2024 may` |
| `12_trig.fs` | sines and cosines with integers, times 10000 |
| `13_sqrt.fs` | square roots by adding odd numbers |
| `14_radix.fs` | numbers in other bases |
| `15_ascii.fs` | the ASCII table in hexadecimal, octal and decimal |
| `16_random.fs` | random numbers, and a game: `100 limit`, then `50 guess` |
| `17_array.fs` | an array with `create allot`, `cells +` |
| `18_does.fs` | `create does>`: a constant that talks, a vector of three |

Changed from the originals: the calendar took 2000 for a common year
(it is a leap year); `isqrt` gives the floor of the root (the original
went one above for a number that is not a square); `poem`, `help-me`,
`sin10k`, `isqrt` are new names, the old ones (`THEORY`, `help`, `sin`,
`sqrt`) are words of Lugforth or of the standard, and Lugforth ignores
case.
