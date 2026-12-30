pico-ym
also pico
: show ( -- )  6 0 do  ym-voice i cells + @ 1- 0 max .  loop cr ;
: in ( status d1 d2 -- )  midi_feed  midi-read 0= if ." lost " exit then  ym-midi-event ;
.( empty: ) midi-read . cr
144 60 100 midi_feed  .( read: ) midi-read . . . . cr
248 0 0 midi_feed  240 1 2 midi_feed  .( system: ) midi-read . cr
144 60 100 in  144 64 100 in  144 67 100 in  .( chord: ) show
128 64 0 in  .( release: ) show
144 60 0 in  .( velocity0: ) show
153 40 100 in  .( drums: ) show
176 123 0 in  .( alloff: ) show
144 61 9 in 144 62 9 in 144 63 9 in 144 64 9 in 144 65 9 in 144 66 9 in  .( six: ) show
144 70 9 in  .( seventh: ) show
144 70 9 in  .( again: ) show
.( depth: ) depth . cr
bye
