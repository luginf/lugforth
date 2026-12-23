// Copyright 2026 Luginfo10
// https://luginf.github.io/lugforth/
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
	"encoding/binary"
	"errors"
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
	flag.StringVar(&foregroundFile, "foreground", "", "the PNG drawn in the adaptive icon (with -adaptive)")
	flag.StringVar(&adaptiveFile, "adaptive", "", "a compiled adaptive-icon XML (make_adaptive_icon.sh): the launcher draws -icon in it")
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
		if adaptiveFile != "" && foregroundFile != "" {
			if table, err = setAdaptive(entries, table, adaptiveFile); err != nil {
				return err
			}
			if err := arsc.SetContent(table); err != nil {
				return err
			}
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

var adaptiveFile, foregroundFile string

// the template has no resource of ours for the foreground of the adaptive icon (its table
// cannot grow), so the files of a drawable the app does not need are replaced by it: a frame
// of the animation of a SeekBar thumb. adaptive_icon.xml says the same name.
const foregroundResource = "abc_scrubber_control_to_pressed_mtrl_005"

// poolString: the byte range of string i of a string pool (of resources.arsc), in the table
func poolString(t []byte, pool, i int) (start, n int, utf8 bool) {
	count := int(binary.LittleEndian.Uint32(t[pool+8:]))
	flags := binary.LittleEndian.Uint32(t[pool+16:])
	base := pool + int(binary.LittleEndian.Uint32(t[pool+20:]))
	hs := int(binary.LittleEndian.Uint16(t[pool+2:]))
	if i < 0 || i >= count {
		return 0, 0, false
	}
	p := base + int(binary.LittleEndian.Uint32(t[pool+hs+4*i:]))
	if flags&0x100 != 0 {
		l := int(t[p]) // characters, then bytes (one or two bytes each)
		if l&0x80 != 0 {
			p++
		}
		p++
		l = int(t[p])
		if l&0x80 != 0 {
			l = (l&0x7f)<<8 | int(t[p+1])
			p++
		}
		return p + 1, l, true
	}
	l := int(binary.LittleEndian.Uint16(t[p:]))
	if l&0x8000 != 0 {
		l = (l&0x7fff)<<16 | int(binary.LittleEndian.Uint16(t[p+2:]))
		p += 2
	}
	return p + 2, 2 * l, false
}

// setAdaptive: the mdpi file of mipmap/ic_launcher becomes the compiled adaptive-icon XML,
// for "anydpi-v26" (the launcher of Android 8 and later draws the foreground, which is the
// other densities' PNG, in its own shape on a white ground, at the size it wants: a plain
// PNG is shrunk). The table is patched in place (the same length): the density and the
// SDK of that configuration, and its path, res/xx.png -> res/xx.xml. The APK is
// the template's, whose resources.arsc cannot be rebuilt here.
func setAdaptive(entries []*apk.Entry, table []byte, xmlFile string) ([]byte, error) {
	xml, err := os.ReadFile(xmlFile)
	if err != nil {
		return nil, err
	}
	paths, err := apk.ResourcePaths(table, "mipmap", "ic_launcher")
	if err != nil {
		return nil, err
	}
	fg, err := os.ReadFile(foregroundFile)
	if err != nil {
		return nil, err
	}
	fgPaths, err := apk.ResourcePaths(table, "drawable", foregroundResource)
	if err != nil {
		return nil, err
	}
	for _, p := range fgPaths {
		e := apk.Find(entries, p)
		if e == nil || !strings.HasSuffix(p, ".png") {
			return nil, fmt.Errorf("%s: not a PNG of the template", p)
		}
		if err := e.SetContent(fg); err != nil {
			return nil, err
		}
	}
	var path string
	// the smallest PNG is the mdpi one
	best := 1 << 30
	for _, p := range paths {
		e := apk.Find(entries, p)
		if e == nil || !strings.HasSuffix(p, ".png") {
			continue
		}
		old, _ := e.Content()
		if cfg, err := png.DecodeConfig(bytes.NewReader(old)); err == nil && cfg.Width < best {
			best, path = cfg.Width, p
		}
	}
	if path == "" {
		return nil, errors.New("no launcher PNG in the template")
	}

	out := append([]byte(nil), table...)
	hs := int(binary.LittleEndian.Uint16(out[2:]))
	global := hs // the global string pool follows the table header
	// the index of the path in the global pool
	index := -1
	count := int(binary.LittleEndian.Uint32(out[global+8:]))
	for i := 0; i < count; i++ {
		st, n, u8 := poolString(out, global, i)
		if u8 && n == len(path) && string(out[st:st+n]) == path {
			index = i
			break
		}
	}
	if index < 0 {
		return nil, fmt.Errorf("%s not in the string pool of resources.arsc", path)
	}
	st, n, _ := poolString(out, global, index)

	// the type chunk (of the packages) that has an entry whose value is that string
	patched := 0
	off := hs + int(binary.LittleEndian.Uint32(out[global+4:]))
	for off+8 <= len(out) {
		typ := binary.LittleEndian.Uint16(out[off:])
		csize := int(binary.LittleEndian.Uint32(out[off+4:]))
		if csize < 8 || off+csize > len(out) {
			return nil, errors.New("bad chunk in resources.arsc")
		}
		if typ == 0x0200 { // package
			pkg := out[off : off+csize]
			phs := int(binary.LittleEndian.Uint16(pkg[2:]))
			for o := phs; o+8 <= len(pkg); {
				ct := binary.LittleEndian.Uint16(pkg[o:])
				cs := int(binary.LittleEndian.Uint32(pkg[o+4:]))
				if cs < 8 || o+cs > len(pkg) {
					return nil, errors.New("bad chunk in resources.arsc package")
				}
				if ct == 0x0201 && refersTo(pkg[o:o+cs], index) {
					c := pkg[o : o+cs]
					if binary.LittleEndian.Uint32(c[20:]) < 28 {
						return nil, errors.New("configuration too short in resources.arsc")
					}
					binary.LittleEndian.PutUint16(c[20+14:], 0xfffe) // density: any
					binary.LittleEndian.PutUint16(c[20+24:], 26)     // SDK 26 and later
					patched++
				}
				o += cs
			}
		}
		off += csize
	}
	if patched != 1 {
		return nil, fmt.Errorf("%s: %d configurations use it, one expected", path, patched)
	}
	copy(out[st+n-3:], "xml") // the path: .png -> .xml (the same length: the last letters)
	e := apk.Find(entries, path)
	e.Name = path[:len(path)-3] + "xml"
	if err := e.SetContent(xml); err != nil {
		return nil, err
	}
	return out, nil
}

// refersTo: has the type chunk an entry whose value is the global string number index
func refersTo(c []byte, index int) bool {
	hs := int(binary.LittleEndian.Uint16(c[2:]))
	flags := c[9]
	count := int(binary.LittleEndian.Uint32(c[12:]))
	start := int(binary.LittleEndian.Uint32(c[16:]))
	if flags&0x01 != 0 { // sparse
		return false
	}
	found := false
	for i := 0; i < count; i++ {
		var eoff int
		if flags&0x02 != 0 {
			v := binary.LittleEndian.Uint16(c[hs+2*i:])
			if v == 0xffff {
				continue
			}
			eoff = int(v) * 4
		} else {
			v := binary.LittleEndian.Uint32(c[hs+4*i:])
			if v == 0xffffffff {
				continue
			}
			eoff = int(v)
		}
		e := start + eoff
		if e+16 > len(c) {
			continue
		}
		esize := int(binary.LittleEndian.Uint16(c[e:]))
		if binary.LittleEndian.Uint16(c[e+2:])&1 != 0 {
			continue
		}
		val := c[e+esize:]
		if len(val) >= 8 && val[3] == 0x03 && int(binary.LittleEndian.Uint32(val[4:])) == index {
			found = true
		}
	}
	return found
}
