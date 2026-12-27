; Copyright 2026 Luginfo10
; https://luginf.github.io/lugforth/
;
; Licensed under the Apache License, Version 2.0 (the "License");
; you may not use this file except in compliance with the License.
; You may obtain a copy of the License at
;
;     http://www.apache.org/licenses/LICENSE-2.0
;
; Unless required by applicable law or agreed to in writing, software
; distributed under the License is distributed on an "AS IS" BASIS,
; WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
; See the License for the specific language governing permissions and
; limitations under the License.

; The inner interpreter and the primitives of Lugforth in x86-64 assembly (NASM,
; System V ABI), after common/interp.h, primitives.h and calls.h of µEforth
; (Copyright 2021 Bradley D. Nelson), in the same order. Indirect threaded code,
; and the memory layout of the C kernel: the Forth boot does not change.
; The registers kept by a C function hold the Forth machine, so a call to C
; saves nothing. Keeping the top of the stack in a register: as Reva Forth
; (Ron Aaron, public domain, https://github.com/ronaaron/reva) and many others.

bits 64
default rel

%define IPR r12         ; the next cell of the thread
%define RSK r13         ; return stack, grows up, points to its top
%define DSP r14         ; data stack, grows up, points to the second item
%define TOS rbx         ; the top of the data stack
%define TOSd ebx
%define FSP r15         ; float stack (4 bytes each), points to its top
%define SYSR rbp         ; the system area (G_SYS)
; rax: the code field being run (w), on entry of a primitive

%define S_HEAP 0
%define S_CURRENT 8
%define S_CONTEXT 16
%define S_LATESTXT 24
%define S_NOTFOUND 32
%define S_HEAP_START 40
%define S_HEAP_SIZE 48
%define S_STACK_CELLS 56
%define S_BOOT 64
%define S_BOOT_SIZE 72
%define S_TIB 80
%define S_NTIB 88
%define S_TIN 96
%define S_STATE 104
%define S_BASE 112
%define S_ARGC 120
%define S_ARGV 128
%define S_RUNNER 136
%define S_THROW_HANDLER 144
%define S_DOLIT_XT 160
%define S_BUILTINS 200

extern lug_find, lug_parse, lug_convert, lug_evaluate1, lug_fconvert, lug_farray
extern lug_create, lug_variable, lug_constant, lug_colon, lug_does, lug_immediate, lug_semicolon
extern lug_dlsym_word, lug_host_const_word, lug_opcode_source_word, lug_dirent_type_word, lug_fault_trace_word
extern __errno_location
extern sinf, cosf, atan2f, powf, floorf, expf, logf, fminf, fmaxf

%macro CODE 1
  global OP_%1
  align 16
OP_%1:
%endmacro

%macro NEXT 0
  mov rax, [IPR]
  add IPR, 8
  jmp [rax]
%endmacro

; DUPT and DROPT keep the flags.
%macro DUPT 0
  lea DSP, [DSP+8]
  mov [DSP], TOS
%endmacro
%macro DROPT 0
  mov TOS, [DSP]
  lea DSP, [DSP-8]
%endmacro
%macro NIPT 0-1 1
  lea DSP, [DSP-8*%1]
%endmacro
%macro RPUSH 1
  lea RSK, [RSK+8]
  mov [RSK], %1
%endmacro
%macro RPOP 1
  mov %1, [RSK]
  lea RSK, [RSK-8]
%endmacro
%macro PARK 0
  RPUSH IPR
  RPUSH FSP
  DUPT
  RPUSH DSP
%endmacro
%macro UNPARK 0
  RPOP DSP
  DROPT
  RPOP FSP
  RPOP IPR
%endmacro
; a word that pushes the value of one instruction: PUSHW op, instruction...
%macro PUSHW 2+
CODE %1
  DUPT
  %2
  NEXT
%endmacro
; a word that replaces the top
%macro UNARY 2+
CODE %1
  %2
  NEXT
%endmacro
; ( a b -- a op b )
%macro BINARY 2
CODE %1
  %2 [DSP], TOS
  DROPT
  NEXT
%endmacro
%macro SHIFTW 2
CODE %1
  mov rcx, TOS
  DROPT
  %2 TOS, cl
  NEXT
%endmacro
; ( a b -- flag ) with the condition of cmp a, b
%macro COMPARE 2
CODE %1
  xor eax, eax
  cmp [DSP], TOS
  set%2 al
  neg rax
  mov TOS, rax
  NIPT
  NEXT
%endmacro
; ( n -- flag ) n against 0
%macro ZCOMPARE 2
CODE %1
  xor eax, eax
  test TOS, TOS
  set%2 al
  neg rax
  mov TOS, rax
  NEXT
%endmacro

section .text

; cell_t *lug_asm_run(cell_t *rp, G_SYS *sys): runs the thread parked on rp until
; YIELD, which gives rp back. After the 6 pushes and the 8 bytes, rsp is aligned
; on 16: the primitives call C as they are.
global lug_asm_run
lug_asm_run:
  push rbp
  push rbx
  push r12
  push r13
  push r14
  push r15
  sub rsp, 8
  mov SYSR, rsi
  mov RSK, rdi
  UNPARK
  NEXT

; ---------------------------------------------------------------------------
; The words of the port (ports/posix/main.c and host.h)
; ---------------------------------------------------------------------------

CODE DLSYM
  mov rdi, [DSP]
  mov rsi, TOS
  call lug_dlsym_word
  mov TOS, rax
  NIPT
  NEXT
CODE OPCODE_SOURCE
  mov rdi, TOS
  call lug_opcode_source_word
  mov TOS, rax
  NEXT
PUSHW DARWIN_P, xor TOSd, TOSd
PUSHW HAIKU_P, xor TOSd, TOSd
CODE HOST_CONST
  mov rdi, [DSP]
  mov rsi, TOS
  call lug_host_const_word
  mov TOS, rax
  NIPT
  NEXT
CODE DIRENT_TYPE
  mov rdi, [DSP]
  mov rsi, TOS
  call lug_dirent_type_word
  mov TOS, rax
  NIPT
  NEXT
CODE ERRNO_INTERNAL
  DUPT
  call __errno_location
  movsxd TOS, dword [rax]
  NEXT
CODE FAULT_TRACE
  DUPT
  call lug_fault_trace_word
  mov TOS, rax
  NEXT

; ---------------------------------------------------------------------------
; Calls of C functions (common/calls.h)
; ---------------------------------------------------------------------------

; ( ... addr-of-the-code ) code: sp = f(sp, &fp)
CODE CALLCODE
  mov rcx, [rax+8]
  mov [rsp], FSP
  DUPT
  mov rdi, DSP
  mov rsi, rsp
  xor eax, eax
  call rcx
  mov DSP, rax
  mov FSP, [rsp]
  DROPT
  NEXT

; CALLn ( a1 ... an f -- r ): the function is the top, al = 0 for the variadic ones.
%macro CALLN 1
CODE CALL%1
%if %1 > 0
  lea DSP, [DSP-8*%1]
%endif
%assign onstack 0
%if %1 > 6
%assign onstack %1-6
%endif
%assign pad (onstack & 1)*8
%if pad
  sub rsp, pad
%endif
%assign i %1
%rep onstack
  push qword [DSP+8*i]
%assign i i-1
%endrep
%if %1 >= 1
  mov rdi, [DSP+8]
%endif
%if %1 >= 2
  mov rsi, [DSP+16]
%endif
%if %1 >= 3
  mov rdx, [DSP+24]
%endif
%if %1 >= 4
  mov rcx, [DSP+32]
%endif
%if %1 >= 5
  mov r8, [DSP+40]
%endif
%if %1 >= 6
  mov r9, [DSP+48]
%endif
  xor eax, eax
  call TOS
  mov TOS, rax
%if onstack
  add rsp, onstack*8+pad
%endif
  NEXT
%endmacro

%assign n 0
%rep 16
CALLN n
%assign n n+1
%endrep

; ---------------------------------------------------------------------------
; Floating point
; ---------------------------------------------------------------------------

CODE DOFLIT
  mov eax, [IPR]
  lea FSP, [FSP+4]
  mov [FSP], eax
  add IPR, 8
  NEXT
PUSHW FPAT, mov TOS, FSP
CODE FPSTORE
  mov FSP, TOS
  DROPT
  NEXT
CODE FLAT   ; the floats are single: F@ is SF@
CODE FAT
  mov eax, [TOS]
  add FSP, 4
  mov [FSP], eax
  DROPT
  NEXT
CODE FLSTORE
CODE FSTORE
  mov eax, [FSP]
  mov [TOS], eax
  sub FSP, 4
  DROPT
  NEXT
CODE FDUP
  mov eax, [FSP]
  add FSP, 4
  mov [FSP], eax
  NEXT
CODE FNIP
  mov eax, [FSP]
  sub FSP, 4
  mov [FSP], eax
  NEXT
CODE FDROP
  sub FSP, 4
  NEXT
CODE FOVER
  mov eax, [FSP-4]
  add FSP, 4
  mov [FSP], eax
  NEXT
CODE FSWAP
  mov eax, [FSP]
  mov ecx, [FSP-4]
  mov [FSP-4], eax
  mov [FSP], ecx
  NEXT
CODE FROT
  mov eax, [FSP-8]
  mov ecx, [FSP-4]
  mov edx, [FSP]
  mov [FSP-8], ecx
  mov [FSP-4], edx
  mov [FSP], eax
  NEXT
CODE FNEGATE
  xor dword [FSP], 0x80000000
  NEXT
CODE FABS
  and dword [FSP], 0x7fffffff
  NEXT

; cmpss gives the mask -1 or 0, false on a NaN (but <>), as C.
%macro FZTEST 2
CODE %1
  DUPT
  movss xmm0, [FSP]
  xorps xmm1, xmm1
  cmp%2ss xmm0, xmm1
  movd eax, xmm0
  movsxd TOS, eax
  sub FSP, 4
  NEXT
%endmacro
FZTEST FZLESS, lt
FZTEST FZEQUAL, eq

; ( F: a b -- ) ( -- flag ): the two operands, as offsets under FSP
%macro FTEST 4
CODE %1
  DUPT
  movss xmm0, [FSP-%3]
  movss xmm1, [FSP-%4]
  cmp%2ss xmm0, xmm1
  movd eax, xmm0
  movsxd TOS, eax
  sub FSP, 8
  NEXT
%endmacro
FTEST FEQUAL, eq, 4, 0
FTEST FLESS, lt, 4, 0
FTEST FGREATER, lt, 0, 4
FTEST FNEQUAL, neq, 4, 0
FTEST FLESSEQ, le, 4, 0
FTEST FGREATEREQ, le, 0, 4

%macro FARITH 2
CODE %1
  movss xmm0, [FSP-4]
  %2 xmm0, [FSP]
  sub FSP, 4
  movss [FSP], xmm0
  NEXT
%endmacro
FARITH FPLUS, addss
FARITH FMINUS, subss
FARITH FSTAR, mulss
FARITH FSLASH, divss

CODE FINVERSE
  mov eax, 0x3f800000
  movd xmm0, eax
  divss xmm0, [FSP]
  movss [FSP], xmm0
  NEXT
CODE STOF
  cvtsi2ss xmm0, TOS
  add FSP, 4
  movss [FSP], xmm0
  DROPT
  NEXT
CODE FTOS
  DUPT
  cvttss2si TOS, dword [FSP]
  sub FSP, 4
  NEXT
CODE FCONVERT
  add FSP, 4
  mov rdi, [DSP]
  mov rsi, TOS
  mov rdx, FSP
  call lug_fconvert
  mov TOS, rax
  test rax, rax
  jnz .ok
  sub FSP, 4
.ok:
  NIPT
  NEXT

PUSHW SFLOAT, mov TOSd, 4
UNARY SFLOATS, shl TOS, 2
UNARY SFLOATPLUS, add TOS, 4
CODE PI_CONST
  add FSP, 4
  mov dword [FSP], __float32__(3.14159265359)
  NEXT

%macro FUNARY 2
CODE %1
  movss xmm0, [FSP]
  call %2 wrt ..plt
  movss [FSP], xmm0
  NEXT
%endmacro
FUNARY FSIN, sinf
FUNARY FCOS, cosf
FUNARY FLOOR, floorf
FUNARY FEXP, expf
FUNARY FLN, logf
CODE FSQRT
  sqrtss xmm0, [FSP]
  movss [FSP], xmm0
  NEXT
CODE FSINCOS
  movss xmm0, [FSP]
  call cosf wrt ..plt
  movss [FSP+4], xmm0
  movss xmm0, [FSP]
  call sinf wrt ..plt
  movss [FSP], xmm0
  add FSP, 4
  NEXT
%macro FBINARY 2
CODE %1
  movss xmm0, [FSP-4]
  movss xmm1, [FSP]
  call %2 wrt ..plt
  sub FSP, 4
  movss [FSP], xmm0
  NEXT
%endmacro
FBINARY FATAN2, atan2f
FBINARY FSTARSTAR, powf
FBINARY FMIN, fminf
FBINARY FMAX, fmaxf

; The words on arrays of floats: farray() of core.h. %3, %4: what fp does before and after.
%macro FARRAY 2-4 0, 0
CODE %1
%if %3
  add FSP, %3
%endif
  DUPT
  mov edi, %2
  mov rsi, DSP
  mov rdx, FSP
  call lug_farray
  mov DSP, rax
  DROPT
%if %4
  sub FSP, %4
%endif
  NEXT
%endmacro
FARRAY VFILL, 0, 0, 4
FARRAY VPLUS, 1
FARRAY VMINUS, 2
FARRAY VSTAR, 3
FARRAY VSLASH, 4
FARRAY VSCALE, 5, 0, 8
FARRAY VAXPY, 6, 0, 4
FARRAY VSQRT, 7
FARRAY VCLAMP, 8, 0, 8
FARRAY VDOT, 9, 4, 0
FARRAY VGATHER, 10
FARRAY VSCATTERPLUS, 11

; ---------------------------------------------------------------------------
; Tier 2: the headers of the words, DO and the loops
; The header under xt: name, link (xt-16), flags (xt-8), name length (xt-7),
; size of the body in cells (xt-6).
; ---------------------------------------------------------------------------

UNARY TOFLAGS, movzx TOSd, byte [TOS-8]
UNARY TOFLAGSAT, sub TOS, 8
UNARY TOPARAMS, movzx TOSd, word [TOS-6]
CODE TOSIZE
  movzx eax, byte [TOS-7]
  add eax, 7
  and eax, -8
  movzx ecx, word [TOS-6]
  lea TOS, [rax+rcx*8+24]
  NEXT
UNARY TOLINKAT, sub TOS, 16
UNARY TOLINK, mov TOS, [TOS-16]
CODE TONAME
  DUPT
  test byte [TOS-8], 8          ; BUILTIN_MARK: the link holds the address of the name
  jz .header
  mov rax, [TOS-16]
  jmp .done
.header:
  movzx ecx, byte [TOS-7]
  add ecx, 7
  and ecx, -8
  lea rax, [TOS-16]
  sub rax, rcx
.done:
  mov [DSP], rax
  movzx TOSd, byte [TOS-7]
  NEXT
CODE aligned
  add TOS, 7
  and TOS, -8
  NEXT
CODE align
  mov rax, [SYSR+S_HEAP]
  add rax, 7
  and rax, -8
  mov [SYSR+S_HEAP], rax
  NEXT
CODE fill32
  mov rax, TOS                  ; the value
  DROPT
  mov rcx, TOS                  ; the count
  DROPT
  mov rdi, TOS                  ; the address
  DROPT
  rep stosd
  NEXT

CODE PDO
  mov rax, [DSP]
  RPUSH rax
  RPUSH TOS
  mov TOS, [DSP-8]
  NIPT 2
  NEXT
CODE PQDO
  cmp TOS, [DSP]
  je .skip
  mov rax, [DSP]
  RPUSH rax
  RPUSH TOS
  mov TOS, [DSP-8]
  NIPT 2
  add IPR, 8
  NEXT
.skip:
  mov TOS, [DSP-8]
  NIPT 2
  mov IPR, [IPR]
  NEXT
; A loop ends on the signed overflow of x + step, x = index - limit + MIN_INT.
CODE PLOOP
  mov rax, [RSK]
  mov rcx, rax
  sub rax, [RSK-8]
  btc rax, 63
  add rax, 1
  jo .end
  add rcx, 1
  mov [RSK], rcx
  mov IPR, [IPR]
  NEXT
.end:
  sub RSK, 16
  add IPR, 8
  NEXT
CODE PPLOOP
  mov rax, [RSK]
  sub rax, [RSK-8]
  btc rax, 63
  add rax, TOS
  jo .end
  add [RSK], TOS
  DROPT
  mov IPR, [IPR]
  NEXT
.end:
  DROPT
  sub RSK, 16
  add IPR, 8
  NEXT

; ---------------------------------------------------------------------------
; Tier 1
; ---------------------------------------------------------------------------

PUSHW ZERO, xor TOSd, TOSd
PUSHW ONE, mov TOSd, 1
PUSHW NEGATIVEONE, mov TOS, -1
CODE nip
  NIPT
  NEXT
CODE rdrop
  sub RSK, 8
  NEXT

; */MOD: rdx:rax = a * b, the quotient floored, without the trap of idiv when
; it does not fit a cell (C keeps its low cell). The magnitudes are divided in
; two steps. Leaves the quotient in rcx and the remainder in rax.
%macro MULDIVMOD 0
  mov rax, [DSP]
  imul qword [DSP-8]
  NIPT
  mov r8, rax
  mov r9, rdx                   ; d = r9:r8
  mov r10, rdx
  xor r10, TOS                  ; its sign: (d < 0) xor (n < 0)
  test r9, r9
  jns .positive
  neg r8
  adc r9, 0
  neg r9
.positive:
  mov rcx, TOS
  mov rax, rcx
  neg rax
  cmovns rcx, rax               ; rcx = |n|
  mov rax, r9
  xor edx, edx
  div rcx                       ; n = 0: SIGFPE
  mov rax, r8
  div rcx
  test r10, r10
  jns .quotient
  neg rax
.quotient:
  mov rcx, rax                  ; a, truncated
  mov rsi, rax
  imul rsi, TOS                 ; a * n in 64 bits, against d in 128
  mov rax, [DSP+8]
  imul qword [DSP]              ; rdx:rax = d again
  mov r8, rax                   ; its low cell
  cmp rax, rsi
  jne .floor
  sar rsi, 63
  cmp rdx, rsi
  je .exact
.floor:
  shr r10, 63
  sub rcx, r10
.exact:
  mov rsi, rcx
  imul rsi, TOS
  mov rax, r8
  sub rax, rsi                  ; remainder, its low cell
%endmacro

CODE STARSLASH
  MULDIVMOD
  mov TOS, rcx
  NIPT
  NEXT
CODE STAR
  imul TOS, [DSP]
  NIPT
  NEXT

; rax = quotient floored, rdx = the remainder of the truncated division
%macro FLOORDIV 0
  mov rax, [DSP]
  mov rdx, rax
  or rdx, TOS
  shr rdx, 32
  jnz %%wide
  div TOSd                      ; both positive and short: much faster than idiv on 64 bits
  jmp %%done                    ; the quotient is floored already
%%wide:
  cqo
  idiv TOS
  test rdx, rdx
  jz %%done
  mov rcx, [DSP]
  xor rcx, TOS
  shr rcx, 63
  sub rax, rcx
%%done:
%endmacro
CODE SLASHMOD
  FLOORDIV
  mov rcx, rax
  imul rcx, TOS
  sub [DSP], rcx
  mov TOS, rax
  NEXT
CODE SLASH
  FLOORDIV
  NIPT
  mov TOS, rax
  NEXT
CODE MOD
  FLOORDIV
  imul rax, TOS
  mov TOS, [DSP]
  sub TOS, rax
  NIPT
  NEXT
UNARY invert, not TOS
UNARY negate, neg TOS
CODE MINUS
  mov rax, [DSP]
  sub rax, TOS
  mov TOS, rax
  NIPT
  NEXT
CODE rot
  mov rax, [DSP-8]
  mov rcx, [DSP]
  mov [DSP-8], rcx
  mov [DSP], TOS
  mov TOS, rax
  NEXT
CODE MROT
  mov rax, TOS
  mov TOS, [DSP]
  mov rcx, [DSP-8]
  mov [DSP], rcx
  mov [DSP-8], rax
  NEXT
CODE QDUP
  test TOS, TOS
  jz .no
  DUPT
.no:
  NEXT

COMPARE LESS, l
COMPARE GREATER, g
COMPARE LESSEQ, le
COMPARE GREATEREQ, ge
COMPARE EQUAL, e
COMPARE NOTEQUAL, ne
ZCOMPARE ZNOTEQUAL, ne

PUSHW bl, mov TOSd, 32
PUSHW nl, mov TOSd, 10
UNARY ONEPLUS, add TOS, 1
UNARY ONEMINUS, sub TOS, 1
UNARY TWOSTAR, shl TOS, 1
UNARY TWOSLASH, sar TOS, 1
UNARY FOURSTAR, shl TOS, 2
UNARY FOURSLASH, sar TOS, 2
CODE PLUSSTORE
  mov rax, [DSP]
  add [TOS], rax
  mov TOS, [DSP-8]
  NIPT 2
  NEXT
UNARY CELLPLUS, add TOS, 8
UNARY cells, shl TOS, 3
UNARY CELLSLASH, sar TOS, 3
CODE TWODROP
  mov TOS, [DSP-8]
  NIPT 2
  NEXT
CODE TWODUP
  mov rax, [DSP]
  mov [DSP+8], TOS
  mov [DSP+16], rax
  add DSP, 16
  NEXT
CODE THREEDUP
  mov rax, [DSP-8]
  mov rcx, [DSP]
  mov [DSP+8], TOS
  mov [DSP+16], rax
  mov [DSP+24], rcx
  add DSP, 24
  NEXT
CODE TWOAT
  DUPT
  mov rax, [TOS+8]
  mov [DSP], rax
  mov TOS, [TOS]
  NEXT
CODE TWOSTORE
  mov rax, [DSP]
  mov [TOS], rax
  mov rax, [DSP-8]
  mov [TOS+8], rax
  mov TOS, [DSP-16]
  NIPT 3
  NEXT

; ( from to n -- ) one byte after the other, from the low end: nothing if n <= 0
CODE cmove
  mov rcx, TOS
  mov rdi, [DSP]
  mov rsi, [DSP-8]
  test rcx, rcx
  jle .done
  rep movsb
.done:
  mov TOS, [DSP-16]
  NIPT 3
  NEXT
CODE cmove2                     ; cmove>: from the high end
  mov rcx, TOS
  mov rdi, [DSP]
  mov rsi, [DSP-8]
  jmp .test
.byte:
  mov al, [rsi+rcx-1]
  mov [rdi+rcx-1], al
  dec rcx
.test:
  test rcx, rcx
  jg .byte
  mov TOS, [DSP-16]
  NIPT 3
  NEXT
CODE fill                       ; ( a n ch -- )
  mov rax, TOS
  mov rcx, [DSP]
  mov rdi, [DSP-8]
  rep stosb
  mov TOS, [DSP-16]
  NIPT 3
  NEXT
%macro FILLWITH 2
CODE %1                         ; ( a n -- )
  mov rcx, TOS
  mov rdi, [DSP]
  mov eax, %2
  rep stosb
  mov TOS, [DSP-8]
  NIPT 2
  NEXT
%endmacro
FILLWITH erase, 0
FILLWITH blank, 32

CODE min
  cmp [DSP], TOS
  cmovl TOS, [DSP]
  NIPT
  NEXT
CODE max
  cmp [DSP], TOS
  cmovg TOS, [DSP]
  NIPT
  NEXT
CODE abs
  mov rax, TOS
  neg TOS
  cmovs TOS, rax
  NEXT

PUSHW here, mov TOS, [SYSR+S_HEAP]
CODE allot
  add [SYSR+S_HEAP], TOS
  DROPT
  NEXT
CODE COMMA
  mov rax, [SYSR+S_HEAP]
  mov [rax], TOS
  add qword [SYSR+S_HEAP], 8
  DROPT
  NEXT
CODE CCOMMA
  mov rax, [SYSR+S_HEAP]
  mov [rax], bl
  add qword [SYSR+S_HEAP], 1
  DROPT
  NEXT

PUSHW THEAP, lea TOS, [SYSR+S_HEAP]
PUSHW current, lea TOS, [SYSR+S_CURRENT]
PUSHW TCONTEXT, lea TOS, [SYSR+S_CONTEXT]
PUSHW TLATESTXT, lea TOS, [SYSR+S_LATESTXT]
PUSHW TNOTFOUND, lea TOS, [SYSR+S_NOTFOUND]
PUSHW THEAP_START, lea TOS, [SYSR+S_HEAP_START]
PUSHW THEAP_SIZE, lea TOS, [SYSR+S_HEAP_SIZE]
PUSHW TSTACK_CELLS, lea TOS, [SYSR+S_STACK_CELLS]
PUSHW TBOOT, lea TOS, [SYSR+S_BOOT]
PUSHW TBOOT_SIZE, lea TOS, [SYSR+S_BOOT_SIZE]
PUSHW TTIB, lea TOS, [SYSR+S_TIB]
PUSHW NTIB, lea TOS, [SYSR+S_NTIB]
PUSHW TIN, lea TOS, [SYSR+S_TIN]
PUSHW state, lea TOS, [SYSR+S_STATE]
PUSHW base, lea TOS, [SYSR+S_BASE]
PUSHW ARGC, lea TOS, [SYSR+S_ARGC]
PUSHW ARGV, lea TOS, [SYSR+S_ARGV]
PUSHW RUNNER, lea TOS, [SYSR+S_RUNNER]
PUSHW TTHROW_HANDLER, lea TOS, [SYSR+S_THROW_HANDLER]
CODE context
  DUPT
  mov TOS, [SYSR+S_CONTEXT]
  add TOS, 8
  NEXT
PUSHW latestxt, mov TOS, [SYSR+S_LATESTXT]

CODE LBRACKET
  mov qword [SYSR+S_STATE], 0
  NEXT
CODE RBRACKET
  mov qword [SYSR+S_STATE], -1
  NEXT
; literal and ALITERAL: DOLIT then the top, in the dictionary
%macro LITERALW 1
CODE %1
  mov rcx, [SYSR+S_HEAP]
  mov rax, [SYSR+S_DOLIT_XT]
  mov [rcx], rax
  mov [rcx+8], TOS
  add rcx, 16
  mov [SYSR+S_HEAP], rcx
  DROPT
  NEXT
%endmacro
LITERALW literal

; ---------------------------------------------------------------------------
; Tier 0, the kernel
; ---------------------------------------------------------------------------

CODE NOP
  NEXT
ZCOMPARE ZEQUAL, e
UNARY ZLESS, sar TOS, 63
COMPARE ULESS, b
CODE PLUS
  add TOS, [DSP]
  NIPT
  NEXT
CODE USMOD
  mov rax, [DSP]
  xor edx, edx
  div TOS
  mov [DSP], rdx
  mov TOS, rax
  NEXT
CODE SSMOD
  MULDIVMOD
  mov [DSP], rax
  mov TOS, rcx
  NEXT
SHIFTW LSHIFT, shl
SHIFTW RSHIFT, shr
SHIFTW ARSHIFT, sar
BINARY AND, and
BINARY OR, or
BINARY XOR, xor

CODE ALTDUP
  DUPT
  NEXT
CODE SWAP
  mov rax, [DSP]
  mov [DSP], TOS
  mov TOS, rax
  NEXT
PUSHW OVER, mov TOS, [DSP-8]
CODE ALTDROP
  DROPT
  NEXT

UNARY AT, mov TOS, [TOS]
UNARY SLAT, movsxd TOS, dword [TOS]
UNARY ULAT, mov TOSd, [TOS]
UNARY SWAT, movsx TOS, word [TOS]
UNARY UWAT, movzx TOSd, word [TOS]
UNARY CAT, movzx TOSd, byte [TOS]
%macro STOREW 2
CODE %1
  mov rax, [DSP]
  mov [TOS], %2
  mov TOS, [DSP-8]
  NIPT 2
  NEXT
%endmacro
STOREW STORE, rax
STOREW LSTORE, eax
STOREW WSTORE, ax
STOREW CSTORE, al

PUSHW SPAT, mov TOS, DSP
CODE SPSTORE
  mov DSP, TOS
  DROPT
  NEXT
PUSHW RPAT, mov TOS, RSK
CODE RPSTORE
  mov RSK, TOS
  DROPT
  NEXT
UNARY LOCALAT, mov TOS, [TOS+RSK]
CODE LOCALSTORE
  mov rax, [DSP]
  mov [TOS+RSK], rax
  mov TOS, [DSP-8]
  NIPT 2
  NEXT
CODE LOCALPLUSSTORE
  mov rax, [DSP]
  add [TOS+RSK], rax
  mov TOS, [DSP-8]
  NIPT 2
  NEXT
CODE TOR
  RPUSH TOS
  DROPT
  NEXT
CODE FROMR
  DUPT
  RPOP TOS
  NEXT
PUSHW RAT, mov TOS, [RSK]

CODE EXECUTE
  mov rax, TOS
  DROPT
  jmp [rax]
CODE BRANCH
  mov IPR, [IPR]
  NEXT
CODE 0BRANCH
  mov rcx, TOS
  DROPT
  test rcx, rcx
  jz .jump
  add IPR, 8
  NEXT
.jump:
  mov IPR, [IPR]
  NEXT
CODE DONEXT
  sub qword [RSK], 1
  jc .end                       ; it was 0
  mov IPR, [IPR]
  NEXT
.end:
  sub RSK, 8
  add IPR, 8
  NEXT
CODE DOLIT
  DUPT
  mov TOS, [IPR]
  add IPR, 8
  NEXT
CODE DOSET
  mov rax, [IPR]
  mov [rax], TOS
  add IPR, 8
  DROPT
  NEXT
CODE DOCOL
  RPUSH IPR
  lea IPR, [rax+8]
  NEXT
PUSHW DOCON, mov TOS, [rax+8]
PUSHW DOVAR, lea TOS, [rax+8]
PUSHW DOCREATE, lea TOS, [rax+16]
CODE DODOES
  DUPT
  lea TOS, [rax+16]
  RPUSH IPR
  mov IPR, [rax+8]
  NEXT
LITERALW ALITERAL

PUSHW CELL, mov TOSd, 8
PUSHW LONG_SIZE, mov TOSd, 8
CODE PFIND
  mov rdi, [DSP]
  mov rsi, TOS
  call lug_find
  mov TOS, rax
  NIPT
  NEXT
CODE PARSE
  DUPT
  mov rdi, TOS
  mov rsi, DSP
  call lug_parse
  mov TOS, rax
  NEXT
CODE CONVERT
  mov rdi, [DSP]
  mov rsi, TOS
  mov rdx, [SYSR+S_BASE]
  mov rcx, DSP
  call lug_convert
  mov TOS, rax
  test rax, rax
  jnz .number
  NIPT
.number:
  NEXT
%macro CWORD 2
CODE %1
  call %2
  NEXT
%endmacro
CWORD CREATE, lug_create
CWORD VARIABLE, lug_variable
CWORD 1, lug_immediate      ; IMMEDIATE: core.h defines that name as 1
CWORD SEMICOLON, lug_semicolon
CWORD COLON, lug_colon
CODE CONSTANT
  mov rdi, TOS
  call lug_constant
  DROPT
  NEXT
CODE DOES
  mov rdi, IPR
  call lug_does
  RPOP IPR
  NEXT
CODE TOBODY
  mov rax, [TOS]
  lea rcx, [OP_DOCREATE]
  cmp rax, rcx
  je .two
  lea rcx, [OP_DODOES]
  cmp rax, rcx
  je .two
  add TOS, 8
  NEXT
.two:
  add TOS, 16
  NEXT
PUSHW SYS, mov TOS, SYSR
CODE YIELD
  PARK
  mov rax, RSK
  add rsp, 8
  pop r15
  pop r14
  pop r13
  pop r12
  pop rbx
  pop rbp
  ret
CODE EVALUATE1
  PARK
  mov rdi, RSK
  call lug_evaluate1
  mov RSK, rax
  UNPARK
  mov rax, TOS
  DROPT
  test rax, rax
  jz .nothing
  jmp [rax]
.nothing:
  NEXT
CODE EXIT
  RPOP IPR
  NEXT
CODE TBUILTINS
  DUPT
  mov TOS, [SYSR+S_BUILTINS]
  add TOS, 16
  NEXT

section .note.GNU-stack noalloc noexec nowrite progbits
