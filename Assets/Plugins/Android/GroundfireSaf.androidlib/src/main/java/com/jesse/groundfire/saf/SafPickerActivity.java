package com.jesse.groundfire.saf;

import android.app.Activity;
import android.content.Intent;
import android.content.SharedPreferences;
import android.net.Uri;
import android.os.Bundle;

// Build #480 (Jesse): transparent trampoline that launches the
// Android Storage Access Framework folder picker
// (ACTION_OPEN_DOCUMENT_TREE), takes the persistable read/write
// grant, and records the chosen tree URI in SharedPreferences.
// Plain Unity C# cannot receive onActivityResult, so the C# side
// (ExternalFolderIO) polls the pick stamp recorded here.
public class SafPickerActivity extends Activity {
    private static final int REQUEST_TREE = 4711;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        try {
            Intent intent = new Intent(Intent.ACTION_OPEN_DOCUMENT_TREE);
            intent.addFlags(Intent.FLAG_GRANT_READ_URI_PERMISSION
                    | Intent.FLAG_GRANT_WRITE_URI_PERMISSION
                    | Intent.FLAG_GRANT_PERSISTABLE_URI_PERMISSION
                    | Intent.FLAG_GRANT_PREFIX_URI_PERMISSION);
            startActivityForResult(intent, REQUEST_TREE);
        } catch (Exception e) {
            record(null, true);
            finish();
        }
    }

    @Override
    protected void onActivityResult(int requestCode, int resultCode, Intent data) {
        super.onActivityResult(requestCode, resultCode, data);
        Uri uri = (data != null) ? data.getData() : null;
        if (requestCode == REQUEST_TREE && resultCode == RESULT_OK && uri != null) {
            try {
                int flags = Intent.FLAG_GRANT_READ_URI_PERMISSION
                        | Intent.FLAG_GRANT_WRITE_URI_PERMISSION;
                getContentResolver().takePersistableUriPermission(uri, flags);
                record(uri.toString(), false);
            } catch (Exception e) {
                record(null, true);
            }
        } else {
            record(null, true);
        }
        finish();
    }

    private void record(String treeUri, boolean cancelled) {
        SharedPreferences prefs =
                getSharedPreferences(SafBridge.PREFS, MODE_PRIVATE);
        SharedPreferences.Editor editor = prefs.edit();
        if (treeUri != null) {
            editor.putString(SafBridge.KEY_TREE_URI, treeUri);
        }
        editor.putBoolean(SafBridge.KEY_CANCELLED, cancelled);
        editor.putLong(SafBridge.KEY_PICK_STAMP, System.currentTimeMillis());
        editor.apply();
    }
}
