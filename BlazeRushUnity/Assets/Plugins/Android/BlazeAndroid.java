package com.jzzz.blazerush;

import android.app.Activity;
import android.content.ActivityNotFoundException;
import android.content.Intent;
import android.content.ClipData;
import android.net.Uri;
import androidx.core.content.FileProvider;
import java.io.File;
import android.view.HapticFeedbackConstants;
import android.view.KeyEvent;

import com.unity3d.player.UnityPlayer;
import com.unity3d.player.UnityPlayerGameActivity;

public final class BlazeAndroid extends UnityPlayerGameActivity {
    private static volatile String session;

    public static void bindSession(String name) {
        session = name;
    }

    // Consume both halves so GameActivity cannot also synthesize Escape.
    @Override public boolean dispatchKeyEvent(KeyEvent event) {
        if (event.getKeyCode() != KeyEvent.KEYCODE_BACK)
            return super.dispatchKeyEvent(event);
        if (event.getAction() == KeyEvent.ACTION_UP && !event.isCanceled())
            onBackPressed();
        return true;
    }

    @Override public void onBackPressed() {
        String target = session;
        if (target == null || target.isEmpty()) moveTaskToBack(true);
        else UnityPlayer.UnitySendMessage(target, "HandleAndroidBack", "");
    }

    public static boolean share(Activity activity, String text, String title, String path) {
        Intent send = new Intent(Intent.ACTION_SEND)
                .setType("text/plain")
                .putExtra(Intent.EXTRA_SUBJECT, title)
                .putExtra(Intent.EXTRA_TITLE, title)
                .putExtra(Intent.EXTRA_TEXT, text);
        if (!path.isEmpty()) {
            try {
                Uri image = FileProvider.getUriForFile(activity, activity.getPackageName() + ".scores", new File(path));
                send.setType("image/jpeg")
                        .putExtra(Intent.EXTRA_STREAM, image)
                        .addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION);
                send.setClipData(ClipData.newUri(activity.getContentResolver(), title, image));
            } catch (IllegalArgumentException | SecurityException unavailable) {
                send.setType("text/plain").removeExtra(Intent.EXTRA_STREAM);
            }
        }
        try {
            activity.startActivity(Intent.createChooser(send, title));
            return true;
        } catch (ActivityNotFoundException | SecurityException unavailable) {
            return false;
        }
    }

    public static void feedback(Activity activity, boolean strong) {
        int kind = strong ? HapticFeedbackConstants.LONG_PRESS : HapticFeedbackConstants.CLOCK_TICK;
        activity.runOnUiThread(() -> {
            if (!activity.isFinishing() && !activity.isDestroyed())
                activity.getWindow().getDecorView().performHapticFeedback(kind);
        });
    }
}
