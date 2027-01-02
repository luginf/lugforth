# Build and test the examples: the two benchmarks (bench_sieve, bench_lines
# -- lugforth vs plain C vs uxn) and a headless load-test of the SDL2 demos.
#
#   make bench            build + run both benchmarks, all three languages
#   make view-lines        watch bench_lines draw, in a real window (lugforth)
#   make smoke             headless load-test of every SDL2 example
#   make help              list all targets
#
# Needs, depending on the target: a C compiler + SDL2 dev headers (pkg-config
# sdl2), uxnasm/uxncli/uxnemu (https://100r.co/site/uxn.html), and
# ../out/posix/lugforth built (ninja posix at the repo root).

LUGFORTH   ?= ../out/posix/lugforth
CC        ?= cc
CFLAGS    ?= -O2
SDL2_FLAGS := $(shell pkg-config --cflags --libs sdl2 2>/dev/null)
UXNASM    ?= uxnasm
UXNCLI    ?= uxncli
UXNEMU    ?= uxnemu
SMOKE_TIMEOUT ?= 5

SDL2_EXAMPLES := graphics/gfx_demo.fs games/gfx_breakout.fs music/gfx_drums.fs music/fm/gfx_fm.fs music/synth/gfx_synth.fs music/gfx_pianoroll.fs games/gfx_roguelike.fs graphics/gfx_3d.fs graphics/gfx_plants.fs graphics/gfx_world.fs graphics/gfx_cloth.fs games/gfx_2048.fs games/gfx_tetris.fs games/gfx_pacman.fs games/gfx_digger.fs games/gfx_floe.fs games/gfx_corridor.fs games/gfx_loderunner.fs games/gfx_dungeon.fs graphics/gfx_sprited.fs games/gfx_snake.fs games/gfx_invaders.fs games/gfx_minesweeper.fs games/gfx_mastermind.fs graphics/gfx_mouse_test.fs graphics/gfx_magnoquill.fs games/gfx_raycaster.fs graphics/gfx_turtle.fs games/chess/gfx_chess.fs games/draughts/gfx_draughts.fs games/hnefatafl/gfx_hnefatafl.fs games/reversi/gfx_reversi.fs games/hexxataxx/gfx_hexxataxx.fs games/mortelle/gfx_mortelle.fs games/ur/gfx_ur.fs games/qaranta/gfx_qaranta.fs games/halebarde/gfx_halebarde.fs games/pinball/pinball.fs games/pinball/play_raid.fs games/pinball/play_night.fs system/varvara/varvara.fs system/varvara/launch.fs utils/filer.fs utils/desktop.fs utils/rpn/gfx_rpn.fs

.PHONY: help bench test-ports \
        bench-sieve bench-sieve-c bench-sieve-fs bench-sieve-uxn \
        bench-lines bench-lines-c bench-lines-fs bench-lines-uxn \
        view-lines view-lines-c view-lines-uxn view \
        smoke clean

help:
	@echo "make bench             build + run both benchmarks, all three languages"
	@echo "make bench-sieve        just the pure-computation benchmark (sieve of Eratosthenes)"
	@echo "make bench-lines        just the drawing-throughput benchmark (headless, for timing)"
	@echo "make view-lines         bench_lines.fs in a real SDL2 window (lugforth)"
	@echo "make view-lines-c       bench_lines.c in a real SDL2 window (C)"
	@echo "make view-lines-uxn     bench_lines.tal in uxnemu (real window)"
	@echo "make view              all three of the above, one after another"
	@echo "make test-ports         tests of the logic of 2048, 3d, inference, the r3 games, chess, draughts, hnefatafl, reversi, hexxataxx, mortelle, ur, gemlug, the lessons, the Uxntal assembler, forth2c (needs cc) and the random ABC tunes"
	@echo "make smoke              headless load-test of every SDL2 example (catches load/syntax errors)"
	@echo "make clean              remove built binaries and .rom files"

# ---- bench_sieve: pure computation, no display ----

bench-sieve: bench-sieve-c bench-sieve-fs bench-sieve-uxn

bench/bench_sieve: bench/bench_sieve.c
	$(CC) $(CFLAGS) -o $@ $<

bench-sieve-c: bench/bench_sieve
	@echo "--- C ---"
	@./bench/bench_sieve

bench-sieve-fs:
	@echo "--- lugforth ---"
	@$(LUGFORTH) bench/bench_sieve.fs

bench/bench_sieve.rom: bench/bench_sieve.tal
	$(UXNASM) $< $@

bench-sieve-uxn: bench/bench_sieve.rom
	@echo "--- uxn ---"
	@time $(UXNCLI) $<

# ---- bench_lines: drawing throughput, headless timing ----

bench-lines: bench-lines-c bench-lines-fs bench-lines-uxn

bench/bench_lines: bench/bench_lines.c
	$(CC) $(CFLAGS) -o $@ $< $(SDL2_FLAGS)

bench-lines-c: bench/bench_lines
	@echo "--- C+SDL2 (headless) ---"
	@SDL_VIDEODRIVER=dummy ./bench/bench_lines

bench-lines-fs:
	@echo "--- lugforth+SDL2 (headless) ---"
	@BENCH_HEADLESS=1 SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy $(LUGFORTH) bench/bench_lines.fs

bench/bench_lines.rom: bench/bench_lines.tal
	$(UXNASM) $< $@

bench-lines-uxn: bench/bench_lines.rom
	@echo "--- uxn (headless) ---"
	@time $(UXNCLI) $<

bench: bench-sieve bench-lines

# ---- visual: the same bench_lines, but with a real window left open ----

view-lines:
	$(LUGFORTH) bench/bench_lines.fs

view-lines-c: bench/bench_lines
	./bench/bench_lines

view-lines-uxn: bench/bench_lines.rom
	$(UXNEMU) $<

view: view-lines view-lines-c view-lines-uxn

# ---- smoke test: every interactive SDL2 example loads and runs a while
# without erroring out (catches the "Error including" class of bug found
# repeatedly while writing these: a couple of seconds under a dummy video/
# audio driver is enough to reach the main loop and stay there) ----

# the logic of the ports from eForth Windows (2048, 3d, inference) and of the games
# after r3forth (tetris, snake, minesweeper) and mastermind: each test prints PASS
test-ports:
	@mkdir -p /tmp/claude
	@for t in games/2048_tests.fs graphics/3d_tests.fs utils/inference/inference_tests.fs utils/inference/lamp_diagnosis_tests.fs games/games_tests.fs games/floe_tests.fs games/raycaster_tests.fs graphics/turtle_tests.fs games/zmachine_tests.fs games/chess/chess_tests.fs games/draughts/draughts_tests.fs games/hnefatafl/hnefatafl_tests.fs games/reversi/reversi_tests.fs games/hexxataxx/hexxataxx_tests.fs games/mortelle/mortelle_tests.fs games/ur/ur_tests.fs games/qaranta/qaranta_tests.fs games/halebarde/halebarde_tests.fs utils/filer_ops_tests.fs utils/rpn/rpn_tests.fs utils/gemlug/gemlug_tests.fs graphics/gl_obj_tests.fs graphics/cloth_tests.fs music/ym2612/ym2612_tests.fs music/ym2612/vgm_tests.fs music/ym2149/ym2149_tests.fs music/ym2149/vgm_ay_tests.fs music/ym2149/ymf_tests.fs music/ym2149/z80_tests.fs music/ym2149/ayf_tests.fs music/sid/mos6502_tests.fs music/sid/sid_tests.fs music/synth/synth_tests.fs music/ym2612/glitch_tests.fs lessons/lessons_tests.fs system/varvara/uxntal_tests.fs utils/forth2c/forth2c_tests.fs; do \
	  printf "%-20s " "$$t"; \
	  out=$$(cd .. && SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy $(LUGFORTH:../%=%) examples/$$t 2>&1 | tail -1); echo "$$out"; \
	  case "$$out" in PASS*) ;; *) exit 1;; esac; \
	done
	@printf "%-20s " music/abc_random_tests.fs; \
	out=$$(cd .. && $(LUGFORTH:../%=%) examples/music/abc_random_tests.fs 2>&1 | grep 'ALL TESTS PASSED'); echo "$${out:-FAILED}"; test -n "$$out"
	@printf "%-20s " utils/forth2c/jit_tests.fs; \
	out=$$(cd .. && $(LUGFORTH:../%=%)-jit examples/utils/forth2c/jit_tests.fs 2>&1 | tail -1); echo "$$out"; case "$$out" in PASS*) ;; *) exit 1;; esac

smoke:
	@for f in $(SDL2_EXAMPLES); do \
	  printf "%-22s " "$$f"; \
	  log=$$(mktemp); \
	  SDL_VIDEODRIVER=dummy SDL_AUDIODRIVER=dummy timeout $(SMOKE_TIMEOUT) $(LUGFORTH) $$f >"$$log" 2>&1; \
	  code=$$?; \
	  if [ $$code = 124 ]; then echo "ok (reached the main loop)"; \
	  elif [ $$code = 0 ]; then echo "ok (exited cleanly)"; \
	  else echo "FAIL (exit $$code):"; sed 's/^/    /' "$$log"; fi; \
	  rm -f "$$log"; \
	done

clean:
	rm -f bench/bench_sieve bench/bench_lines bench/bench_sieve.rom bench/bench_lines.rom bench/bench_sieve.rom.sym bench/bench_lines.rom.sym
