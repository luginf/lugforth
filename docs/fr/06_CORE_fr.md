# Les mots fondamentaux par l'exemple

Le Forth s'apprend en essayant. Chaque exemple ci-dessous tient sur une
ligne : tapez-la après l'invite `>` et Lugforth répond sur la ligne
suivante (les réponses montrées viennent d'une vraie exécution). Ce qui
suit `\` n'est qu'un commentaire pour vous. Changez un nombre,
échangez deux mots, cassez tout : la pile ne mord pas.

## La pile

Chaque mot prend ses arguments sur la pile et y laisse ses résultats.
`.s` montre toute la pile sans la modifier : le nombre entre `<>` est le
nombre d'éléments, le sommet est à droite.

```
> 1 2 3 .s                                \ trois nombres empilés
<3> 1 2 3

> 1 2 dup .s                              \ dup copie le sommet
<3> 1 2 2

> 1 2 drop .s                             \ drop jette le sommet
<1> 1

> 1 2 swap .s                             \ swap échange les deux du dessus
<2> 2 1

> 1 2 over .s                             \ over copie le deuxième par-dessus
<3> 1 2 1

> 1 2 3 rot .s                            \ rot amène le troisième au sommet
<3> 2 3 1

> 1 2 3 -rot .s                           \ -rot fait l'inverse
<3> 3 1 2

> 1 2 nip .s                              \ nip retire le deuxième
<1> 2

\ tuck copie le sommet sous le deuxième
> 1 2 tuck .s
<3> 2 1 2

> 1 2 3 4 2swap .s                        \ 2swap échange deux paires
<4> 3 4 1 2

> 1 2 2dup .s                             \ 2dup copie la paire du dessus
<4> 1 2 1 2

\ ?dup ne copie que si ce n'est pas zéro
> 0 ?dup .s
<1> 0

> 5 ?dup .s                               \ ici ce n'est pas zéro
<2> 5 5

> 7 8 9 depth .                           \ depth compte les éléments
3

\ pick copie l'élément de rang n (0 est le sommet)
> 10 20 30 2 pick .
10

\ >r et r> rangent un nombre sur la pile de retour
> : t 1 2 >r 3 r> .s ; t
<3> 1 3 2
```

## Arithmétique et comparaisons

Les nombres sont entiers par défaut. Une comparaison laisse `-1` pour
vrai et `0` pour faux, c'est pourquoi `if` et `and` s'en servent.

```
> 7 3 + .                                 \ addition
10

> 7 3 - .                                 \ soustraction
4

> 7 3 * .                                 \ multiplication
21

> 7 3 / .                                 \ division entière
2

> 7 3 mod .                               \ le reste
1

> 7 3 /mod .s                             \ reste et quotient ensemble
<2> 1 2

\ */ multiplie puis divise, sans dépassement: 10 x 3 / 4
> 10 3 4 */ .
7

> 5 negate .                              \ change le signe
-5

> -5 abs .                                \ valeur absolue
5

> 3 9 min 3 9 max .s                      \ le plus petit et le plus grand
<2> 3 9

> 5 1+ 5 1- .s                            \ ajoute ou retire un
<2> 6 4

> 5 2* 20 2/ .s                           \ double et moitié
<2> 10 10

> 3 4 < .                                 \ 3 est inférieur à 4: vrai
-1

> 3 4 > .                                 \ faux
0

> 3 3 = .                                 \ égal
-1

> 3 4 <> .                                \ différent
-1

> 0 0= .                                  \ 0= teste la nullité
-1

> -3 0< .                                 \ 0< teste la négativité
-1

> 12 10 and .                             \ bit à bit: 1100 et 1010 donne 1000
8

> 12 10 or .                              \ 1100 ou 1010 donne 1110
14

> 12 10 xor .                             \ 1100 xor 1010 donne 0110
6

> 0 invert .                              \ tous les bits inversés
-1

\ décalage à gauche: 1 x 2 quatre fois
> 1 4 lshift .
16

> 256 2 rshift .                          \ décalage à droite: 256 / 4
64

> : t hex 255 . decimal ; t               \ affiche en hexadécimal
FF
```

## Mémoire (variables, constantes, tables)

Une variable donne l'adresse d'une cellule ; `@` la lit, `!` l'écrit.
Une constante ou une valeur donne le nombre lui-même. `create` donne un
nom à la mémoire libre suivante, et `,` y range un nombre.

```
> variable v  5 v !  v @ .                \ ! range, @ lit
5

> variable v  5 v !  3 v +!  v @ .        \ +! ajoute à la cellule
8

\ une constante: le nom donne le nombre
> 10 constant ten  ten 2 * .
20

> 5 value n  n .  8 to n  n .             \ une valeur se change avec to
5 8

\ une table de trois cellules; cells convertit en octets
> create tab 10 , 20 , 30 ,  tab 2 cells + @ .
30

\ allot réserve des octets, c! et c@ travaillent sur un octet
> create buf 4 allot  65 buf c!  buf c@ .
65

\ fill remplit chaque octet
> create b 4 allot  b 4 42 fill  b 3 + c@ .
42

\ votre propre sorte de mot avec create ... does>: ici un tableau
> : array create cells allot does> swap cells + ; 5 array a  9 2 a !  2 a @ .
9
```

## Décisions et boucles

Ces mots s'emploient dans une définition. `if` consomme un indicateur ;
`do` prend la limite et le départ ; `i` est le compteur de boucle.

```
\ if ... else ... then, imbriqués
> : sign dup 0< if drop ." negative" else 0= if ." zero" else ." positive" then then ; -5 sign cr 0 sign cr 3 sign
negative
zero
positive

> : t 5 0 do i . loop ; t                 \ do ... loop compte de 0 à 4
0 1 2 3 4

> : t 10 0 do i . 3 +loop ; t             \ +loop avance par pas de 3
0 3 6 9

\ j est le compteur de la boucle extérieure
> : t 3 1 do 3 1 do j . i . space loop loop ; t
1 1  1 2  2 1  2 2

\ leave sort de la boucle plus tôt
> : t 10 0 do i 5 = if leave then i . loop ; t
0 1 2 3 4

\ begin ... until répète jusqu'à ce que l'indicateur soit vrai
> : t 5 begin dup . 1- dup 0= until drop ; t
5 4 3 2 1

\ begin ... while ... repeat teste au milieu
> : t 1 begin dup 100 < while dup . 2* repeat drop ; t
1 2 4 8 16 32 64

\ case choisit entre des valeurs
> : name case 1 of ." one" endof 2 of ." two" endof ." other" endcase ; 2 name cr 9 name
two
other
```

## Texte

Une chaîne est une adresse et une longueur. `s"` en fabrique une, `type`
l'affiche, `."` affiche un texte directement.

```
\ ." affiche un texte, dans une définition
> : t ." Hello" ; t
Hello

> s" Forth" type                          \ s" puis type
Forth

> s" Forth" nip .                         \ la longueur d'une chaîne
5

\ emit affiche un caractère d'après son code
> 65 emit 66 emit
AB

> char A .                                \ le code d'un caractère
65

> 3 spaces ." x"                          \ spaces affiche des espaces
   x

\ .r affiche un nombre dans un champ de 6
> 42 6 .r
    42

\ /string saute les premiers caractères
> s" hello" 1 /string type
ello

> s" abc" s" abd" compare .               \ compare donne -1, 0 ou 1
-1

\ parcourir une chaîne caractère par caractère
> : t s" abc" 0 do dup i + c@ emit loop drop ; t
abc
```

## Nombres à virgule flottante

Les nombres réels ont leur propre pile. Un nombre est réel s'il porte un
`e` : `2e`, `1.5e`. `s>f` convertit un entier, `f>s` revient, et `f.`
affiche.

```
> 2e 3e f+ f.                             \ addition réelle
5.000000

> 1e 3e f/ f.                             \ division réelle
0.333333

> 2e fsqrt f.                             \ racine carrée
1.414213

\ convertir des entiers, puis diviser
> 10 s>f 4 s>f f/ f.
2.500000

> 7.9e f>s .                              \ f>s supprime les décimales
7
```

## Fabriquer vos propres mots

Une définition n'est qu'un début : le Forth permet de créer de nouvelles
sortes de mots, de choisir un comportement plus tard, ou d'écrire des
mots qui écrivent du code.

```
> : sq dup * ; 5 sq .                     \ une définition simple
25

\ recurse permet à un mot de s'appeler lui-même: 5 x 4 x 3 x 2 x 1
> : fact dup 1 > if dup 1- recurse * then ; 5 fact .
120

\ create ... does>: chaque mot fabriqué garde son propre compte
> : counter create 0 , does> dup @ 1+ dup rot ! ; counter n  n . n . n .
1 2 3

\ :noname fabrique un mot sans nom; execute l'exécute
> :noname 3 3 + . ; execute
6

\ ' trouve un mot, execute l'exécute: ici +
> 2 3 ' + execute .
5

\ defer fabrique un mot dont l'action se choisit plus tard avec is
> defer greet  : hello ." Hello" ; ' hello is greet  greet
Hello

\ immediate et postpone: votre propre nom pour if
> : si postpone if ; immediate  : t 1 si ." yes" then ; t
yes

\ variables locales, nommées au lieu d'être jonglées sur la pile
> : area { w h -- a } w h * ; 3 4 area .
12

\ evaluate interprète une chaîne comme si on l'avait tapée
> s" 2 3 +" evaluate .
5
```

## Regarder à l'intérieur

Le Forth est ouvert : on peut demander comment un mot est fait et
regarder la mémoire.

```
\ see montre comment un mot est défini
> : sq dup * ; see sq
: sq 
    DUP * 
;

\ dump montre les octets: le nombre de gauche est l'adresse, elle varie
> create d 65 c, 66 c, 67 c,  d 3 dump
134682232 65 66 67
```

## Pour continuer

Chaque mot du système, avec son effet sur la pile, est dans le chapitre
*Les mots de Lugforth*. `see nom` montre comment un mot est défini, et
`words` liste les mots utilisables. D'autres exemples, dans le même
esprit, se trouvent dans *Forth is Fun* :
<https://gitlab.com/garvalf/forth-is-fun/>.
