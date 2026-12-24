\ Copyright 2026 Luginfo10
\ https://luginf.github.io/lugforth/
\
\ Licensed under the Apache License, Version 2.0 (the "License");
\ you may not use this file except in compliance with the License.
\ You may obtain a copy of the License at
\
\     http://www.apache.org/licenses/LICENSE-2.0
\
\ Unless required by applicable law or agreed to in writing, software
\ distributed under the License is distributed on an "AS IS" BASIS,
\ WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
\ See the License for the specific language governing permissions and
\ limitations under the License.

\ The network for Gemlug on Linux: a TCP socket (the sockets words) and TLS
\ by libssl.so.3 and libcrypto.so.3 (OpenSSL 3), called as the SDL2 words are.
\ Not standard Forth: gemlug.fs must be read before it. It sets TRANSPORT.
\ Gemini does not check a chain of authorities: the certificate is usually
\ self-signed, and trusted at the first visit (TOFU, cert-check of gemlug.fs).
\ Only IPv4 (gethostbyname), 10 seconds without a byte ends a read (the
\ option numbers are the ones of Linux). Tested against `openssl s_server`.

also posix also sockets

z" libssl.so.3" shared-library ssl
z" libcrypto.so.3" shared-library crypto
z" TLS_client_method" 0 ssl TLS_client_method
z" SSL_CTX_new" 1 ssl SSL_CTX_new
z" SSL_CTX_ctrl" 4 ssl SSL_CTX_ctrl
z" SSL_new" 1 ssl SSL_new
z" SSL_set_fd" 2 ssl SSL_set_fd
z" SSL_ctrl" 4 ssl SSL_ctrl
z" SSL_connect" 1 ssl SSL_connect
z" SSL_write" 3 ssl SSL_write
z" SSL_read" 3 ssl SSL_read
z" SSL_shutdown" 1 ssl SSL_shutdown
z" SSL_free" 1 ssl SSL_free
z" SSL_get1_peer_certificate" 1 ssl SSL_get1_peer_certificate
z" EVP_sha256" 0 crypto EVP_sha256
z" X509_digest" 4 crypto X509_digest
z" X509_free" 1 crypto X509_free

0 value ctx
: tls-init ( -- )
   TLS_client_method SSL_CTX_new to ctx
   ctx 123 771 0 SSL_CTX_ctrl drop ;   \ SSL_CTRL_SET_MIN_PROTO_VERSION: TLS 1.2 and up

( ---- TCP ---- )
create host-z 300 allot
: z-host ( a n -- z )   255 min dup >r  host-z swap move  0 host-z r> + c!  host-z ;
sockaddr gaddr
create timeout 10 , 0 ,                       \ struct timeval: 10 s
: tcp-open ( ha hn port -- fd|-1 )
   >r z-host gethostbyname dup 0= if r> 2drop -1 exit then
   r> gaddr ->port!   ->h_addr gaddr ->addr!
   AF_INET SOCK_STREAM 0 socket dup 0< if exit then
   dup SOL_SOCKET 20 timeout 16 setsockopt drop
   dup SOL_SOCKET 21 timeout 16 setsockopt drop
   dup gaddr sizeof(sockaddr_in) connect 0< if close drop -1 exit then ;

( ---- The fingerprint of the certificate: SHA-256, in capital hex ---- )
create md 64 allot   create mdlen 8 allot   create fp-c 2 allot
s-buffer fp-s
: fingerprint ( cert -- a n )
   fp-s s-clear   0 mdlen !
   EVP_sha256 md mdlen X509_digest drop
   mdlen ul@ 0 ?do
     md i + c@ dup 4 rshift hex-digit fp-c c!  15 and hex-digit fp-c 1+ c!  fp-c 2 fp-s s+
   loop  fp-s s@ ;
\ called when a known host shows another certificate: ( ha hn fa fn -- trust? )
defer cert-changed
: refuse-change ( ha hn fa fn -- f )   2drop 2drop 0 ;
' refuse-change is cert-changed

( ---- One request ---- )
1048576 constant resp-max
resp-max allocate throw constant resp-buf
: tls-close ( conn fd -- )   {: conn fd :}   conn SSL_shutdown drop   conn SSL_free drop   fd close drop ;
: tls-send ( conn qa qn -- f )   {: conn qa qn | off r :}
   0 to off
   begin off qn < while
     conn qa off + qn off - SSL_write to r
     r 1 < if 0 exit then
     off r + to off
   repeat -1 ;
: tls-fetch ( ha hn port qa qn -- ra rn ior )   {: ha hn port qa qn | fd conn cert got more :}
   ha hn port tcp-open to fd   fd 0< if 0 0 -10 exit then
   ctx 0= if tls-init then
   ctx SSL_new to conn
   conn 55 0 ha hn z-host SSL_ctrl drop          \ the name of the host (SNI)
   conn fd SSL_set_fd drop
   conn SSL_connect 1 <> if conn fd tls-close 0 0 -11 exit then
   conn SSL_get1_peer_certificate to cert
   cert 0= if conn fd tls-close 0 0 -12 exit then
   cert fingerprint ha hn 2swap cert-check ( 0 new, 1 known, 2 changed )
   cert X509_free drop
   2 = if
     ha hn fp-s s@ cert-changed 0= if conn fd tls-close 0 0 -20 exit then
     ha hn fp-s s@ tofu-trust
   then
   conn qa qn tls-send 0= if conn fd tls-close 0 0 -13 exit then
   0 to got   -1 to more
   begin more got resp-max < and while
     conn resp-buf got + resp-max got - SSL_read dup 0 > if got + to got else drop 0 to more then
   repeat
   conn fd tls-close
   got 0= if 0 0 -21 exit then
   resp-buf got 0 ;
' tls-fetch is transport

( ---- Where the trusted fingerprints are kept: $HOME/.gemlug_known_hosts ---- )
z" getenv" 1 sysfunc gl-getenv
s-buffer kh-path
: known-hosts-file ( -- a n )
   z" HOME" gl-getenv ?dup if z>s kh-path s! else s" ." kh-path s! then
   s" /.gemlug_known_hosts" kh-path s+   kh-path s@ ;

previous previous
