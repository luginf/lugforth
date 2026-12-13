// Copyright 2026 Luginfo10
//
// Licensed under the Apache License, Version 2.0 (the "License");
// you may not use this file except in compliance with the License.
// You may obtain a copy of the License at
//
//     http://www.apache.org/licenses/LICENSE-2.0
//
// Unless required by applicable law or agreed to in writing, software
// distributed under the License is distributed on an "AS IS" BASIS,
// WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.
// See the License for the specific language governing permissions and
// limitations under the License.

// The APK of the IUP version for Android, made from the template APK of iup-go (its Java
// part, compiled, with the AndroidX libraries): the package renamed, the libraries of each
// ABI and the files (assets/resources) added, signed. No SDK, gradle or javac. It uses the
// packages of iup-go's own packager (cmd/iupkg/internal), so build_iup_apk.sh copies this
// file into cmd/iupkg/lugpack of the iup-go tree and runs it there.
//
//	go run ./lugpack -template t.apk -out x.apk -version 2026.12.13.1 -icon icon.png \
//	  -files dir arm64-v8a=libiupapp.so ...
//
// -sign key.pem picks a key (PEM, key and certificate); without it the debug key of iupkg
// is used, made once in the cache folder of the user (~/.cache/iupkg/debug.pem).
package main

import (
	"archive/zip"
	"bytes"
	"flag"
	"fmt"
	"image/png"
	"io/fs"
	"os"
	"path/filepath"
	"strconv"
	"strings"

	"github.com/gen2brain/iup-go/cmd/iupkg/internal/apk"
	"github.com/gen2brain/iup-go/cmd/iupkg/internal/icon"
	"github.com/gen2brain/iup-go/cmd/iupkg/internal/keys"
)

func main() {
	template := flag.String("template", "", "the template APK of iup-go")
	out := flag.String("out", "lugforth-iup.apk", "the APK made")
	id := flag.String("id", "org.lugforth.iup", "the package name")
	label := flag.String("label", "Lugforth UI", "the name under the icon")
	version := flag.String("version", "1.0", "the version, YYYY.MM.DD.N")
	iconFile := flag.String("icon", "", "the icon, a square PNG")
	files := flag.String("files", "", "a folder: its files go under assets/resources")
	sign := flag.String("sign", "", "a PEM file with the key and the certificate")
	manifest := flag.String("manifest", "", "a compiled manifest used as it is (merged APK: see build_all_apk.sh)")
	dex := flag.String("dex", "", "a dex file added as classes2.dex (the Java of the classic app)")
	assets := flag.String("assets", "", "a folder: its files go under assets/ as they are")
	flag.Parse()
	if err := pack(*template, *out, *id, *label, *version, *iconFile, *files, *sign, *manifest, *dex, *assets, flag.Args()); err != nil {
		fmt.Fprintln(os.Stderr, "lugpack:", err)
		os.Exit(1)
	}
}

// 2026.12.13.1 gives 2026121301: the version code must grow from one version to the next
func versionCode(v string) int {
	p := strings.Split(v, ".")
	if len(p) != 4 {
		return 1
	}
	n := 0
	for i, s := range p {
		d, _ := strconv.Atoi(s)
		if i == 0 {
			n = d
		} else {
			n = n*100 + d
		}
	}
	return n
}

func pack(template, out, id, label, version, iconFile, files, sign, manifestFile, dexFile, assets string, libs []string) error {
	entries, err := apk.ReadTemplate(template)
	if err != nil {
		return err
	}
	manifest := apk.Find(entries, "AndroidManifest.xml")
	arsc := apk.Find(entries, "resources.arsc")
	if manifest == nil || arsc == nil {
		return fmt.Errorf("%s: not an APK template", template)
	}

	// the manifest keeps ENTRY_LIBRARY libiupapp.so: the library is given that name
	data, err := manifest.Content()
	if err != nil {
		return err
	}
	values := apk.ManifestValues{Package: id, Label: label, Version: version,
		Build: versionCode(version), Library: "libiupapp.so"}
	if manifestFile != "" {
		// a manifest made by aapt2 (package, version and entry library already in it)
		if data, err = os.ReadFile(manifestFile); err != nil {
			return err
		}
	} else if data, err = apk.PatchManifest(data, values); err != nil {
		return err
	}
	if err := manifest.SetContent(data); err != nil {
		return err
	}
	table, err := arsc.Content()
	if err != nil {
		return err
	}
	if table, err = apk.RenamePackage(table, id); err != nil {
		return err
	}
	if err := arsc.SetContent(table); err != nil {
		return err
	}

	if iconFile != "" {
		if err := setIcon(entries, table, iconFile); err != nil {
			return err
		}
	}

	for _, l := range libs {
		abi, path, ok := strings.Cut(l, "=")
		if !ok {
			return fmt.Errorf("%s: abi=library.so expected", l)
		}
		so, err := os.ReadFile(path)
		if err != nil {
			return err
		}
		e, err := apk.NewEntry("lib/"+abi+"/"+filepath.Base(path), so, zip.Store, apk.AlignLib)
		if err != nil {
			return err
		}
		entries = append(entries, e)
	}

	if dexFile != "" {
		b, err := os.ReadFile(dexFile)
		if err != nil {
			return err
		}
		e, err := apk.NewEntry("classes2.dex", b, zip.Deflate, 0)
		if err != nil {
			return err
		}
		entries = append(entries, e)
	}

	for _, src := range []struct{ dir, prefix string }{{files, "assets/resources/"}, {assets, "assets/"}} {
		if src.dir == "" {
			continue
		}
		err := filepath.WalkDir(src.dir, func(path string, d fs.DirEntry, err error) error {
			if err != nil || d.IsDir() {
				return err
			}
			rel, err := filepath.Rel(src.dir, path)
			if err != nil {
				return err
			}
			b, err := os.ReadFile(path)
			if err != nil {
				return err
			}
			e, err := apk.NewEntry(src.prefix+filepath.ToSlash(rel), b, zip.Deflate, 0)
			if err != nil {
				return err
			}
			entries = append(entries, e)
			return nil
		})
		if err != nil {
			return err
		}
	}

	var key *keys.Identity
	if sign != "" {
		key, err = keys.Load(sign)
	} else {
		key, err = apk.DebugIdentity()
	}
	if err != nil {
		return err
	}
	if entries, err = apk.SignV1(entries, key); err != nil {
		return err
	}
	if data, err = apk.WriteZip(entries); err != nil {
		return err
	}
	if data, err = apk.SignV2(data, key); err != nil {
		return err
	}
	return os.WriteFile(out, data, 0o644)
}

// each launcher icon of the template, replaced by ours at its size
func setIcon(entries []*apk.Entry, table []byte, iconFile string) error {
	img, err := icon.Load(iconFile)
	if err != nil {
		return err
	}
	paths, err := apk.ResourcePaths(table, "mipmap", "ic_launcher")
	if err != nil {
		return err
	}
	for _, p := range paths {
		e := apk.Find(entries, p)
		if e == nil || !strings.HasSuffix(p, ".png") {
			continue
		}
		old, err := e.Content()
		if err != nil {
			return err
		}
		cfg, err := png.DecodeConfig(bytes.NewReader(old))
		if err != nil {
			return err
		}
		b, err := icon.PNG(icon.Resize(img, cfg.Width))
		if err != nil {
			return err
		}
		if err := e.SetContent(b); err != nil {
			return err
		}
	}
	return nil
}
