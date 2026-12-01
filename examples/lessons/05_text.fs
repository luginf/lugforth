\ 5. Text: the theory that Jack built
\ Lesson after Dr. C. H. Ting (eForth), kept in github.com/chochain/eforth
\ (tests/demo), MIT license: see NOTICE. Standard Forth.

: the           ." the " ;
: that          cr ." that " ;
: this          cr ." this is " the ;
: jack          ." jack builds" ;
: summary       ." summary" ;
: flaw          ." flaw" ;
: mummery       ." mummery" ;
: k             ." constant k" ;
: haze          ." krudite verbal haze" ;
: phrase        ." turn of a plausible phrase" ;
: bluff         ." chaotic confusion and bluff" ;
: stuff         ." cybernetics and stuff" ;
: theory        ." theory " jack ;
: button        ." button to start the machine" ;
: child         ." space child with brow serene" ;
: cybernetics   ." cybernetics and stuff" ;

: hiding        cr ." hiding " the flaw ;
: lay           that ." lay in " the theory ;
: based         cr ." based on " the mummery ;
: saved         that ." saved " the summary ;
: cloak         cr ." cloaking " k ;
: thick ( f -- )   if that else cr ." and " then  ." thickened " the haze ;
: hung          that ." hung on " the phrase ;
: cover ( f -- )   if that ." covered " else cr ." to cover " then bluff ;
: make          cr ." to make with " the cybernetics ;
: pushed        cr ." who pushed " button ;
: without       cr ." without confusion, exposing the bluff" ;
: rest          ." . " cr cr ;

: cloaked   cloak saved based hiding lay rest ;
: poem
   cr this theory rest
   this flaw lay rest
   this mummery hiding lay rest
   this summary based hiding lay rest
   this k saved based hiding lay rest
   this haze cloaked
   this bluff hung 1 thick cloaked
   this stuff 1 cover hung 0 thick cloaked
   this button make 0 cover hung 0 thick cloaked
   this child pushed
   cr ." that made with " cybernetics without hung
   cr ." and, shredding " the haze cloak
   cr ." wrecked " the summary based hiding
   cr ." and demolished " the theory rest ;

cr .( type poem and Enter: )
poem
