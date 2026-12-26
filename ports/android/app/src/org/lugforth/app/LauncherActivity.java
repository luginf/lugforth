package org.lugforth.app;

import android.app.Activity;
import android.app.AlertDialog;
import android.content.ActivityNotFoundException;
import android.content.ClipData;
import android.content.ClipboardManager;
import android.content.ComponentName;
import android.content.DialogInterface;
import android.content.Intent;
import android.graphics.BitmapFactory;
import android.graphics.drawable.GradientDrawable;
import android.net.Uri;
import android.os.Bundle;
import android.view.Gravity;
import android.view.View;
import android.view.ViewGroup;
import android.view.WindowInsets;
import android.widget.ImageView;
import android.widget.LinearLayout;
import android.widget.ScrollView;
import android.widget.TextView;
import android.widget.Toast;

// The first screen: the web version, the native SDL2 version, (in the APK that also holds
// IUP, build_all_apk.sh) the `ui` windows in native Android widgets, and the terminal Lugforth
// for Termux, which this APK carries (ports/android/build_termux.sh).
public class LauncherActivity extends Activity {
  private float dp;

  private int px(float v) { return (int) (v * dp + 0.5f); }

  // IUP's own entry activity (its Java is in the same APK in build_all_apk.sh)
  static final String IUP = "io.github.gen2brain.iupgo.IupLaunchActivity";

  private View choice(String title, String text, final Class<?> target) {
    return choice(title, text, new Intent(this, target));
  }

  private View choice(String title, String text, final Intent go) {
    return card(title, text, new Runnable() {
      @Override public void run() { startActivity(go); }
    });
  }

  private LinearLayout card(String title, String text, final Runnable go) {
    LinearLayout card = new LinearLayout(this);
    card.setOrientation(LinearLayout.VERTICAL);
    card.setPadding(px(20), px(18), px(20), px(18));
    GradientDrawable bg = new GradientDrawable();
    bg.setColor(0xFF3C4043);
    bg.setCornerRadius(px(10));
    card.setBackground(bg);
    TextView t = new TextView(this);
    t.setText(title);
    t.setTextColor(0xFFFFFFFF);
    t.setTextSize(22);
    TextView d = new TextView(this);
    d.setText(text);
    d.setTextColor(0xFFBDC1C6);
    d.setTextSize(15);
    d.setPadding(0, px(6), 0, 0);
    card.addView(t);
    card.addView(d);
    card.setOnClickListener(new View.OnClickListener() {
      @Override public void onClick(View v) {
        go.run();
      }
    });
    LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(
        ViewGroup.LayoutParams.MATCH_PARENT, ViewGroup.LayoutParams.WRAP_CONTENT);
    lp.topMargin = px(16);
    card.setLayoutParams(lp);
    return card;
  }

  // ---- Termux: another app, which may be absent. Nothing is run in it from here (that needs a
  // permission and a setting of Termux): the command is copied, to be pasted there. The APK
  // carries lugforth for Termux (assets/termux), and Termux can read the APK.
  static final String TERMUX = "com.termux", TERMUX_GUI = "com.termux.gui";
  static final String FDROID = "https://f-droid.org/packages/";
  // builds the version of the day; Termux starts in its home folder
  static final String BUILD = "cd ~ && pkg install -y git"
      + " && { [ -d lugforth ] || git clone https://github.com/luginf/lugforth; }"
      + " && cd lugforth && git pull --ff-only && sh ports/termux/install.sh; cd ~";

  // installs the lugforth of this APK when Termux has none or an older one, then runs it
  private String fromApk(String command) {
    return "A='" + getApplicationInfo().sourceDir + "'; unzip -p \"$A\" assets/termux/install.sh"
        + " | sh -s \"$A\" && " + command;
  }

  private TextView termuxText;

  private boolean installed(String pkg) {   // the package must be in <queries> of the manifest
    try {
      getPackageManager().getPackageInfo(pkg, 0);
      return true;
    } catch (android.content.pm.PackageManager.NameNotFoundException e) { return false; }
  }

  private void toast(String s) { Toast.makeText(this, s, Toast.LENGTH_LONG).show(); }

  private void browse(String url) {
    try {
      startActivity(new Intent(Intent.ACTION_VIEW, Uri.parse(url)));
    } catch (ActivityNotFoundException e) { toast(url); }
  }

  private void openTermux(String command) {
    ClipboardManager c = (ClipboardManager) getSystemService(CLIPBOARD_SERVICE);
    c.setPrimaryClip(ClipData.newPlainText("lugforth", command));
    Intent go = getPackageManager().getLaunchIntentForPackage(TERMUX);
    if (go == null) { toast("Termux does not start"); return; }   // disabled, for instance
    toast("Command copied: long press in Termux, Paste, Enter");
    startActivity(go);
  }

  private void missing(String title, String text, final String pkg) {
    new AlertDialog.Builder(this).setTitle(title).setMessage(text)
        .setPositiveButton("Open F-Droid page", new DialogInterface.OnClickListener() {
          @Override public void onClick(DialogInterface d, int i) { browse(FDROID + pkg + "/"); }
        })
        .setNegativeButton("Close", null).show();
  }

  private void termux() {
    if (!installed(TERMUX)) {
      missing("Termux is not installed",
          "Termux is a free terminal for Android. The whole terminal version of Lugforth runs "
          + "in it, with its editors, files and sockets.\n\n"
          + "Install Termux and open it once, then come back here: this app carries Lugforth "
          + "for Termux, and this card gives the command that installs it.", TERMUX);
      return;
    }
    new AlertDialog.Builder(this).setTitle("Lugforth in Termux")
        .setItems(new String[] {
            "Start Lugforth\n(installed from this app if needed)",
            "Games in windows\n(installed from this app if needed)",
            "Build the latest version from GitHub\n(some minutes, needs the network)" },
            new DialogInterface.OnClickListener() {
          @Override public void onClick(DialogInterface d, int i) {
            if (i == 0) openTermux(fromApk("lugforth"));
            else if (i == 2) openTermux(BUILD);
            else if (installed(TERMUX_GUI)) openTermux(fromApk("lugforth-games"));
            else missing("Termux:GUI is not installed",
                "The windows of Lugforth in Termux need the app Termux:GUI. Take it from the "
                + "same shop as Termux (F-Droid or GitHub, not one of each).", TERMUX_GUI);
          }
        })
        .setNegativeButton("Close", null).show();
  }

  @Override protected void onResume() {   // Termux may have been installed meanwhile
    super.onResume();
    termuxText.setText(installed(TERMUX)
        ? "The terminal version: editors, files, sockets, native windows."
        : "Termux is not installed. Tap to see what it is and where to get it.");
  }

  @Override protected void onCreate(Bundle state) {
    super.onCreate(state);
    dp = getResources().getDisplayMetrics().density;
    LinearLayout root = new LinearLayout(this);
    root.setOrientation(LinearLayout.VERTICAL);
    root.setBackgroundColor(0xFF111111);
    root.setGravity(Gravity.CENTER_VERTICAL);
    root.setPadding(px(24), px(24), px(24), px(24));
    LinearLayout head = new LinearLayout(this);
    head.setOrientation(LinearLayout.HORIZONTAL);
    head.setGravity(Gravity.CENTER_VERTICAL);
    int logo = getResources().getIdentifier("ic_launcher", "drawable", getPackageName());
    ImageView img = null;
    if (logo != 0) {
      img = new ImageView(this);
      img.setImageResource(logo);
    } else {
      try {   // the merged APK has no drawable of that name: the logo is an asset
        img = new ImageView(this);
        img.setImageBitmap(BitmapFactory.decodeStream(getAssets().open("logo.png")));
      } catch (java.io.IOException e) { img = null; }
    }
    if (img != null) {
      head.addView(img, new LinearLayout.LayoutParams(px(72), px(72)));
    }
    TextView title = new TextView(this);
    title.setText("Lugforth");
    title.setTextColor(0xFFFFFFFF);
    title.setTextSize(32);
    title.setPadding(px(16), 0, 0, 0);
    head.addView(title);
    root.addView(head);
    root.addView(choice("Web version",
        "The terminal, the games and the demos of the website, without network.",
        WebActivity.class));
    root.addView(choice("SDL2 version",
        "Native Forth with SDL2. The examples are copied to a folder you can edit.",
        SdlActivity.class));
    Intent ui = new Intent().setComponent(new ComponentName(getPackageName(), IUP));
    if (getPackageManager().resolveActivity(ui, 0) != null)
      root.addView(choice("Native windows (UI)",
          "The ui words in real Android widgets: board games, Draw, Calculator, Lugforth live...",
          ui));
    LinearLayout termux = card("Termux version", "", new Runnable() {
      @Override public void run() { termux(); }
    });
    termuxText = (TextView) termux.getChildAt(1);
    root.addView(termux);
    ScrollView page = new ScrollView(this);   // four cards are too high for a small or turned screen
    page.setFillViewport(true);
    page.setBackgroundColor(0xFF111111);
    page.addView(root);
    root.setOnApplyWindowInsetsListener(new View.OnApplyWindowInsetsListener() {
      @Override public WindowInsets onApplyWindowInsets(View v, WindowInsets in) {
        v.setPadding(px(24) + in.getSystemWindowInsetLeft(),
                     px(24) + in.getSystemWindowInsetTop(),
                     px(24) + in.getSystemWindowInsetRight(),
                     px(24) + in.getSystemWindowInsetBottom());
        return in;
      }
    });
    setContentView(page);
  }
}
