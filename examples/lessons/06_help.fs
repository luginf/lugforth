\ 6. A help system that answers your problems (it reads a key)
\ Lesson after Dr. C. H. Ting (eForth), kept in github.com/chochain/eforth
\ (tests/demo), MIT license: see NOTICE. Standard Forth.

: question
   cr cr ." any more problems you want to solve?"
   cr ." what kind ( sex, job, money, health ) ?" cr ;
: help-me
   cr cr ." hello!  my name is creating computer."
   cr ." hi there!"
   cr ." are you enjoying yourself here? (y/n)"
   key 32 or [char] y =
   cr if   cr ." i am glad to hear that."
      else cr ." i am sorry about that."
           cr ." maybe we can brighten your visit a bit."
      then
   cr ." say!"
   cr ." i can solve all kinds of problems except those dealing"
   cr ." with greece."
   question ;
: sex     cr cr ." is your problem too much or too little?" cr ;
: too ;   \ nothing: it makes the sentence read well
: much
   cr cr ." you call that a problem?!!  i should have that problem."
   cr ." if it really bothers you, take a cold shower."
   question ;
: little
   cr cr ." why are you here!"
   cr ." you should be in tokyo or new york or amsterdam or"
   cr ." some place with some action."
   question ;
: health
   cr cr ." my advice to you is:"
   cr ."      1. take two tablets of aspirin."
   cr ."      2. drink plenty of fluids."
   cr ."      3. go to bed (alone)."
   question ;
: job
   cr cr ." i can sympathize with you."
   cr ." i have to work very long every day with no pay."
   cr ." my advice to you, is to open a rental computer store."
   question ;
: money
   cr cr ." sorry!  i am broke too."
   cr ." why don't you sell encyclopedias or marry"
   cr ." someone rich or stop eating, so you won't"
   cr ." need so much money?"
   question ;

cr .( type help-me and Enter, then one of: sex  too much  too little  job  money  health ) cr
