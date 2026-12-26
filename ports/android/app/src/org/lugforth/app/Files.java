package org.lugforth.app;

import android.content.Context;
import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.FileInputStream;
import java.io.FileOutputStream;
import java.io.IOException;
import java.io.InputStream;
import java.io.OutputStream;
import java.util.Properties;
import java.util.zip.CRC32;

// The user's folder, as ~/.local/share/lugforth is for the AppImage: the bundled
// examples are copied to <home>/examples. After an update of the app the examples
// that the user did not change are replaced by the new ones; what the user edited
// or added stays. To know which, examples.crc (in the app's private files) keeps the
// CRC of each example as it was copied.
final class Files {
  private Files() {}

  // Android/data/org.lugforth.app/files, which a file manager or USB can reach
  static File home(Context c) {
    File d = c.getExternalFilesDir(null);
    return d != null ? d : c.getFilesDir();
  }

  static void prepare(Context c, File home) {
    try {
      examples(c, new File(home, "examples"));
      copyTree(c, "lib", new File(home, "lib"));  // lib/ (lib-needs): the app's own copy
      copyTree(c, "forth", home);  // main.fs: always the current one
    } catch (IOException e) {
      android.util.Log.e("lugforth", "copying files failed", e);
    }
  }

  private static void examples(Context c, File dst) throws IOException {
    File record = new File(c.getFilesDir(), "examples.crc");
    Properties crcs = new Properties();
    boolean known = record.exists();
    if (known) {
      try (InputStream in = new FileInputStream(record)) { crcs.load(in); }
    }
    String now;
    try {
      now = "" + c.getPackageManager().getPackageInfo(c.getPackageName(), 0).lastUpdateTime;
    } catch (android.content.pm.PackageManager.NameNotFoundException e) { now = ""; }
    boolean update = !now.equals(crcs.getProperty("/installed"));
    example(c, "examples", dst, crcs, known, update);
    if (!update) return;
    crcs.setProperty("/installed", now);
    File tmp = new File(c.getFilesDir(), "examples.crc.new");
    try (OutputStream out = new FileOutputStream(tmp)) { crcs.store(out, null); }
    if (!tmp.renameTo(record)) throw new IOException("cannot write " + record);
  }

  private static void example(Context c, String asset, File dst, Properties crcs,
      boolean known, boolean update) throws IOException {
    String[] names = c.getAssets().list(asset);
    if (names != null && names.length > 0) {
      dst.mkdirs();
      for (String n : names) example(c, asset + "/" + n, new File(dst, n), crcs, known, update);
      return;
    }
    if (!dst.exists()) {
      copyFile(c, asset, dst);
      if (update) crcs.setProperty(asset, crc(dst));
      return;
    }
    if (!update) return;
    byte[] fresh;
    try (InputStream in = c.getAssets().open(asset)) { fresh = read(in); }
    String fresh_ = crc(fresh), old = crc(dst);
    if (!fresh_.equals(old)) {
      if (!known) {
        // copied by a version that kept no record: edited or only old, nobody knows.
        // The file stays beside the new one, as name.fs.old
        File keep = new File(dst.getPath() + ".old");
        for (int i = 2; keep.exists(); i++) keep = new File(dst.getPath() + ".old" + i);
        if (!dst.renameTo(keep)) return;
      } else if (!old.equals(crcs.getProperty(asset))) {
        return;   // edited by the user: it stays
      }
      copyFile(c, asset, dst);
    }
    crcs.setProperty(asset, fresh_);
  }

  private static byte[] read(InputStream in) throws IOException {
    ByteArrayOutputStream out = new ByteArrayOutputStream();
    byte[] buf = new byte[16384];
    int n;
    while ((n = in.read(buf)) > 0) out.write(buf, 0, n);
    return out.toByteArray();
  }

  private static String crc(byte[] b) {
    CRC32 c = new CRC32();
    c.update(b, 0, b.length);
    return Long.toHexString(c.getValue());
  }

  private static String crc(File f) throws IOException {
    try (InputStream in = new FileInputStream(f)) { return crc(read(in)); }
  }

  private static void copyTree(Context c, String asset, File dst) throws IOException {
    String[] names = c.getAssets().list(asset);
    if (names == null || names.length == 0) {  // a file
      copyFile(c, asset, dst);
      return;
    }
    dst.mkdirs();
    for (String n : names) copyTree(c, asset + "/" + n, new File(dst, n));
  }

  private static void copyFile(Context c, String asset, File dst) throws IOException {
    try (InputStream in = c.getAssets().open(asset);
         FileOutputStream out = new FileOutputStream(dst)) {
      byte[] buf = new byte[16384];
      int n;
      while ((n = in.read(buf)) > 0) out.write(buf, 0, n);
    }
  }
}
