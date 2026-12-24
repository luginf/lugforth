# Gemlug, a browser for the Gemini protocol

[Gemini](https://geminiprotocol.net/) is a small protocol for text: a
request is one line (`gemini://host/path`), the answer one status line
and a body, over TLS on port 1965. The pages are *gemtext*: lines of
text, links (`=> url label`), three levels of headings, lists, quotes and
blocks of preformatted text.

```sh
lugforth examples/utils/gemlug/gemlug_console.fs   # the terminal (Linux, libssl.so.3)
lugforth examples/utils/gemlug/ui_gemlug.fs        # a native window (make -C ports/iup first)
lugforth examples/utils/gemlug/gemlug_tests.fs     # the tests of the engine, PASS at the end
```

In the terminal, `g gemini://host/` goes to a page, the number of a link
follows it, `b` goes back, `r` reloads, `u n` shows the address of link
n, `s file` saves what the page sent (any type), `a` turns the colors
off, `?` lists the commands, `q` quits. A page asked with a status 1x is
an input prompt: type the answer. A redirection is followed (5 at most).

| file | what | words |
|---|---|---|
| `gemlug.fs` | the engine: URLs and relative links, the answer, gemtext, history, trust of certificates; no network | standard |
| `gemlug_tls.fs` | the network: a TCP socket and TLS by `libssl.so.3` and `libcrypto.so.3`; sets `transport` | Lugforth, Linux |
| `gemlug_known.fs` | the known hosts kept in `$HOME/.gemlug_known_hosts` (not on the web: no files) | standard files |
| `gemlug_console.fs` | the terminal browser | standard + `gemlug_tls.fs` |
| `ui_gemlug.fs` | the window: address, Back, Reload, the text, a list of links (double click), a line to answer a question of the site | `ui` |
| `gemlug_tests.fs` | URLs, gemtext, the answer, redirections, history, TOFU, with a mock `transport` | |

## Trust of the certificates

Sites of Gemini use self-signed certificates, so there is no chain to
check. As SSH does, the client keeps the SHA-256 fingerprint of the
certificate of each host at the first visit (TOFU, trust on first use) in
`$HOME/.gemlug_known_hosts`, and asks before accepting another one later.
The console asks `y/n`; the default of `cert-changed` refuses.

## What was tested

The engine with the 148 checks of `gemlug_tests.fs` (also under
`lugforth-mini`). The network part only against a local `openssl
s_server` with a self-signed certificate (a page, the new fingerprint
saved, the same fingerprint again, a changed certificate refused): the
hosts of Gemini are not reachable from the machine where it was written.
`ui_gemlug.fs` was run only in the browser build (`terminal.html`) with
a mock `transport` (a page, a link by double click, a question and its
answer, Back): IUP could not be built there. The page is read while the
window waits (10 seconds at most). Not done yet: client certificates
(status 6x), IPv6 names, pages other than text shown (they are saved),
the SDL2 window.
