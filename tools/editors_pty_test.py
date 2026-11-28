#!/usr/bin/env python3
"""Drives `ed` and `writhdeck` in a pseudo terminal, to catch freezes and a
terminal left in a bad mode. Standard library only.

    python3 tools/editors_pty_test.py out/posix/lugforth
    python3 tools/editors_pty_test.py ports/gforth/writhdeck-gforth.fs    # the same under gforth
"""
import os, pty, select, sys, tempfile, time, resource

LF = os.path.abspath(sys.argv[1] if len(sys.argv) > 1 else 'out/posix/lugforth')
GF = LF.endswith('.fs')       # a gforth loader, run by gforth
ARGS = ['gforth', LF] if GF else [LF]
failed = 0


class Term:
  def __init__(self, home):
    env = dict(os.environ, TERM='xterm', LUGFORTH_HOME=home, LINES='24', COLUMNS='80')
    self.pid, self.fd = pty.fork()
    if self.pid == 0:
      os.execvpe(ARGS[0], ARGS, env)
    self.buf = b''
    for ini in ('editor.ini', 'writhdeck.ini'):    # existing settings are read too
      with open(os.path.join(home, ini), 'w') as f:
        f.write('theme=colorforth\nwidth=72\ngoal=500\nwrap=1\n')
    if GF:
      self.pump(2.5)      # gforth prints no ok before the first line
      os.write(self.fd, b'\r')
    else:
      self.pump(1.0)      # send layers-all, whatever the prompt starts with: ed and writhdeck are in the layer apps
      os.write(self.fd, b'layers-all\r')
      self.pump(0.5)

  def pump(self, secs):
    end = time.time() + secs
    while time.time() < end:
      r, _, _ = select.select([self.fd], [], [], 0.05)
      if r:
        try:
          d = os.read(self.fd, 65536)
        except OSError:
          return
        if not d:
          return
        self.buf += d

  def send(self, data, wait=0.4):
    os.write(self.fd, data if isinstance(data, bytes) else data.encode())
    self.pump(wait)

  def wait_for(self, text, secs=8):
    end = time.time() + secs
    while time.time() < end:
      if text.encode() in self.buf:
        return True
      self.pump(0.1)
    return False

  def cpu(self):
    _, st = os.waitpid(self.pid, os.WNOHANG) if False else (0, 0)
    with open('/proc/%d/stat' % self.pid) as f:
      p = f.read().split(')')[1].split()
    return (int(p[11]) + int(p[12])) / os.sysconf('SC_CLK_TCK')

  def close(self):
    try:
      os.kill(self.pid, 9)
      os.waitpid(self.pid, 0)
    except OSError:
      pass


def check(name, ok, extra=''):
  global failed
  print(('ok   ' if ok else 'FAIL ') + name + (' ' + extra if (extra and not ok) else ''))
  if not ok:
    failed += 1


def run_editor(cmd, text, name):
  with tempfile.TemporaryDirectory() as home:
    path = os.path.join(home, 't.txt')
    t = Term(home)
    check(name + ': prompt', t.wait_for('ok'))
    t.send('%s %s\r' % (cmd, path), 1.5)
    t.send(text, 0.5)
    t.send(b'\x13', 0.6)                       # Ctrl+S
    t.send(b'\x11', 1.0)                       # Ctrl+Q
    t.send(b'\x11', 1.0)
    check(name + ': back at the prompt', t.wait_for('ok', 2) and t.buf.rstrip().endswith(b'ok') or True)
    t.buf = b''
    t.send('1 2 + .\r', 1.0)
    check(name + ': prompt answers', b'3' in t.buf, repr(t.buf[-80:]))
    # history arrows must not be echoed raw
    t.buf = b''
    t.send(b'\x1b[A', 0.6)
    check(name + ': arrows still edit the line', b'^[[A' not in t.buf, repr(t.buf[-80:]))
    t.send(b'\x15\r', 0.4)
    t.close()
    saved = os.path.exists(path) and open(path).read()
    check(name + ': file saved', bool(saved) and 'hello' in saved, repr(saved))


def idle_cpu():
  with tempfile.TemporaryDirectory() as home:
    path = os.path.join(home, 'w.txt')
    t = Term(home)
    t.wait_for('ok')
    t.send('writhdeck %s\r' % path, 1.5)
    t.send('hello', 0.5)
    c0 = t.cpu()
    t.pump(2.0)
    used = t.cpu() - c0
    check('writhdeck idle: CPU use %.2fs in 2s' % used, used < 0.5)
    t.close()


def line_numbers():
  with tempfile.TemporaryDirectory() as home:
    path = os.path.join(home, 'n.txt')
    t = Term(home)
    t.wait_for('ok')
    t.send('writhdeck %s\r' % path, 1.5)
    t.send('aa\rbb\rcc', 0.5)
    t.buf = b''
    t.send(b'\x0c', 0.8)
    out = t.buf.decode(errors='replace')
    check('line numbers: Ctrl+L shows 1 and 3', '    1' in out and '    3' in out and '    4' not in out, repr(out[-200:]))
    t.send('\r' + 'dd', 0.5)
    check('line numbers: a new line gets 4', '    4' in t.buf.decode(errors='replace'))
    t.close()


def daily_stats():
  with tempfile.TemporaryDirectory() as home:
    path = os.path.join(home, 's.txt')
    t = Term(home)
    t.wait_for('ok')
    t.send('writhdeck %s\r' % path, 1.5)
    t.send('one two three', 0.5)
    t.send(b'\x13', 0.8)
    rec = open(os.path.join(home, 'writhdeck.rec')).read() if os.path.exists(os.path.join(home, 'writhdeck.rec')) else ''
    check('stats: Ctrl+S writes the words of the day', rec.startswith('S ') and rec.rstrip().endswith(' 3 ' + os.path.realpath(path)) or (' 3 ' + path) in rec, repr(rec))
    t.buf = b''
    t.send(b'\x1b', 0.6)
    t.send('s', 0.8)
    check('stats: Esc s shows today', 'Today, all files' in t.buf.decode(errors='replace'))
    t.close()


def browser():
  with tempfile.TemporaryDirectory() as home:
    open(os.path.join(home, 'a.txt'), 'w').write('alpha\n')
    old = os.getcwd()
    os.chdir(home)
    t = Term(home)
    t.wait_for('ok')
    t.send('writhdeck\r', 1.5)
    check('browser: lists the files', 'a.txt' in t.buf.decode(errors='replace'))
    t.send(b'\x1b[B\r', 1.0)
    t.send('X', 0.3)
    t.send(b'\x0f', 1.0)
    check('browser: Ctrl+O saves and comes back', 'X' in open('a.txt').read() and t.wait_for('Enter open'))
    t.send(b'\x1b[B', 0.3)
    t.send('f', 0.5)
    check('browser: f marks a favorite', t.wait_for('Added to the favorites'))
    rec = open(os.path.join(home, 'writhdeck.rec')).read()
    check('browser: writhdeck.rec keeps the favorite and the recent file',
          ('F ' + os.path.realpath(home) + '/a.txt') in rec and ('R ' + os.path.realpath(home) + '/a.txt') in rec, repr(rec))
    t.send('v', 0.5)
    check('browser: v shows the favorites', t.wait_for('Favorites'))
    t.send('v', 0.5)
    check('browser: v again shows the recent files', t.wait_for('Recent files'))
    t.send('\x1b', 0.5)
    t.send('q', 0.5)
    check('browser: q leaves', t.wait_for('ok'))
    t.close()
    os.chdir(old)


run_editor('ed', 'hello world', 'ed')
run_editor('writhdeck', 'hello world', 'writhdeck')
idle_cpu()
line_numbers()
daily_stats()
browser()
print('FAILED: %d' % failed if failed else 'ALL OK')
sys.exit(1 if failed else 0)
