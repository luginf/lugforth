# Copyright 2026 Luginfo10
# https://luginf.github.io/lugforth/
#
# Licensed under the Apache License, Version 2.0 (the "License");
# you may not use this file except in compliance with the License.
# You may obtain a copy of the License at
#
#     http://www.apache.org/licenses/LICENSE-2.0
#
# Unless required by applicable law or agreed to in writing, software
# distributed under the License is distributed on an "AS IS" BASIS,
# WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
# See the License for the specific language governing permissions and
# limitations under the License.

# ninja rust: the kernel in Rust (nightly), by its Makefile. Not part of the default build.
import glob
RUST_INPUTS = ['$src/' + f for f in sorted(glob.glob('ports/rust/*.rs') + glob.glob('lib/*.fs'))] + [
    '$src/ports/rust/Makefile', '$src/lib/MANIFEST', '$src/tools/pack_lib.fs',
    '$dst/gen/posix_boot.h', '$dst/gen/posix_mini_boot.h']
Command('$dst/rust/lugforth-rs-full', '$src/ports/rust/main.rs',
        'make -s -C $src/ports/rust FROM_NINJA=1 all full', implicit=RUST_INPUTS, pool='console')
Alias('rust', '$dst/rust/lugforth-rs-full')
