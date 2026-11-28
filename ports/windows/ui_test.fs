\ Run by the release workflow beside lugforth.exe and liblugiup.dll: says whether `ui`
\ opens a window and draws the controls of today (comctl32 version 6).
ui
s" test" ui-window   s" ok" ui-label
also windows
z" liblugiup.dll" dll ui-dll
z" IupGetGlobal" 1 ui-dll ui-global
.( COMCTL32VER6 ) z" COMCTL32VER6" ui-global z>s type cr
bye
