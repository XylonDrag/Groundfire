package com.jesse.groundfire.saf;

import android.app.Activity;
import android.content.ContentResolver;
import android.content.Context;
import android.content.Intent;
import android.content.SharedPreferences;
import android.content.UriPermission;
import android.database.Cursor;
import android.net.Uri;
import android.provider.DocumentsContract;

import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.io.OutputStream;
import java.util.List;

// Build #480 (Jesse): Storage Access Framework bridge called from
// Unity C# (ExternalFolderIO) through JNI. All operations work on
// the user-chosen document tree; subPath is a "/"-separated folder
// path under that tree ("Groundfire/Mods", "Groundfire/Saves").
// Every method is fail-soft: false / null / "" on any error, so a
// revoked grant or a removed SD card can never crash the game.
public class SafBridge {
    static final String PREFS = "groundfire_saf";
    static final String KEY_TREE_URI = "tree_uri";
    static final String KEY_PICK_STAMP = "pick_stamp";
    static final String KEY_CANCELLED = "cancelled";

    private static final String[] PROJECTION = new String[] {
            DocumentsContract.Document.COLUMN_DOCUMENT_ID,
            DocumentsContract.Document.COLUMN_DISPLAY_NAME,
            DocumentsContract.Document.COLUMN_MIME_TYPE,
            DocumentsContract.Document.COLUMN_SIZE
    };

    public static void pickFolder(Activity activity) {
        Intent intent = new Intent(activity, SafPickerActivity.class);
        activity.startActivity(intent);
    }

    public static String chosenTreeUri(Context context) {
        SharedPreferences prefs =
                context.getSharedPreferences(PREFS, Context.MODE_PRIVATE);
        String uri = prefs.getString(KEY_TREE_URI, "");
        return uri == null ? "" : uri;
    }

    public static long lastPickStamp(Context context) {
        SharedPreferences prefs =
                context.getSharedPreferences(PREFS, Context.MODE_PRIVATE);
        return prefs.getLong(KEY_PICK_STAMP, 0L);
    }

    public static boolean lastPickCancelled(Context context) {
        SharedPreferences prefs =
                context.getSharedPreferences(PREFS, Context.MODE_PRIVATE);
        return prefs.getBoolean(KEY_CANCELLED, false);
    }

    public static boolean hasPersistedPermission(Context context, String treeUri) {
        try {
            Uri wanted = Uri.parse(treeUri);
            List<UriPermission> grants =
                    context.getContentResolver().getPersistedUriPermissions();
            for (UriPermission grant : grants) {
                if (wanted.equals(grant.getUri())
                        && grant.isReadPermission()
                        && grant.isWritePermission()) {
                    return true;
                }
            }
        } catch (Exception e) {
            // fall through
        }
        return false;
    }

    public static String displayName(Context context, String treeUri) {
        try {
            Uri tree = Uri.parse(treeUri);
            String rootId = DocumentsContract.getTreeDocumentId(tree);
            Uri docUri = DocumentsContract.buildDocumentUriUsingTree(tree, rootId);
            Cursor cursor = context.getContentResolver().query(
                    docUri, PROJECTION, null, null, null);
            if (cursor != null) {
                try {
                    if (cursor.moveToFirst()) {
                        String name = cursor.getString(1);
                        if (name != null && name.length() > 0) {
                            return name;
                        }
                    }
                } finally {
                    cursor.close();
                }
            }
        } catch (Exception e) {
            // fall through
        }
        return "";
    }

    // Lines of "name\tmime\tsize" for the folder at subPath
    // ("" = the chosen folder itself). "" when missing/unreadable.
    public static String listEntries(Context context, String treeUri, String subPath) {
        try {
            Uri tree = Uri.parse(treeUri);
            String dirId = navigate(context, tree, subPath, false);
            if (dirId == null) {
                return "";
            }
            StringBuilder out = new StringBuilder();
            Cursor cursor = children(context, tree, dirId);
            if (cursor == null) {
                return "";
            }
            try {
                while (cursor.moveToNext()) {
                    String name = cursor.getString(1);
                    String mime = cursor.getString(2);
                    long size = cursor.isNull(3) ? -1L : cursor.getLong(3);
                    if (name == null) {
                        continue;
                    }
                    out.append(name.replace('\t', ' ').replace('\n', ' '))
                            .append('\t')
                            .append(mime == null ? "" : mime)
                            .append('\t')
                            .append(size)
                            .append('\n');
                }
            } finally {
                cursor.close();
            }
            return out.toString();
        } catch (Exception e) {
            return "";
        }
    }

    public static boolean exists(Context context, String treeUri,
                                 String subPath, String name) {
        try {
            Uri tree = Uri.parse(treeUri);
            String dirId = navigate(context, tree, subPath, false);
            return dirId != null && findChild(context, tree, dirId, name) != null;
        } catch (Exception e) {
            return false;
        }
    }

    public static boolean writeFile(Context context, String treeUri, String subPath,
                                    String name, String mime, byte[] data,
                                    boolean overwrite) {
        try {
            Uri tree = Uri.parse(treeUri);
            String dirId = navigate(context, tree, subPath, true);
            if (dirId == null) {
                return false;
            }
            ContentResolver resolver = context.getContentResolver();
            String existingId = findChild(context, tree, dirId, name);
            if (existingId != null) {
                if (!overwrite) {
                    return false;
                }
                Uri existingUri =
                        DocumentsContract.buildDocumentUriUsingTree(tree, existingId);
                DocumentsContract.deleteDocument(resolver, existingUri);
            }
            Uri parentUri = DocumentsContract.buildDocumentUriUsingTree(tree, dirId);
            Uri fileUri = DocumentsContract.createDocument(
                    resolver, parentUri, mime, name);
            if (fileUri == null) {
                return false;
            }
            OutputStream stream = resolver.openOutputStream(fileUri, "wt");
            if (stream == null) {
                return false;
            }
            try {
                stream.write(data);
                stream.flush();
            } finally {
                stream.close();
            }
            return true;
        } catch (Exception e) {
            return false;
        }
    }

    public static byte[] readFile(Context context, String treeUri,
                                  String subPath, String name) {
        try {
            Uri tree = Uri.parse(treeUri);
            String dirId = navigate(context, tree, subPath, false);
            if (dirId == null) {
                return null;
            }
            String fileId = findChild(context, tree, dirId, name);
            if (fileId == null) {
                return null;
            }
            Uri fileUri = DocumentsContract.buildDocumentUriUsingTree(tree, fileId);
            InputStream stream =
                    context.getContentResolver().openInputStream(fileUri);
            if (stream == null) {
                return null;
            }
            try {
                ByteArrayOutputStream buffer = new ByteArrayOutputStream();
                byte[] chunk = new byte[65536];
                int read;
                while ((read = stream.read(chunk)) > 0) {
                    buffer.write(chunk, 0, read);
                }
                return buffer.toByteArray();
            } finally {
                stream.close();
            }
        } catch (Exception e) {
            return null;
        }
    }

    // Walks subPath from the tree root, optionally creating the
    // folders. Returns the document id of the final folder.
    private static String navigate(Context context, Uri tree,
                                   String subPath, boolean create) throws Exception {
        String currentId = DocumentsContract.getTreeDocumentId(tree);
        if (subPath == null || subPath.length() == 0) {
            return currentId;
        }
        String[] parts = subPath.split("/");
        for (String part : parts) {
            if (part.length() == 0) {
                continue;
            }
            String childId = findChild(context, tree, currentId, part);
            if (childId == null) {
                if (!create) {
                    return null;
                }
                Uri parentUri =
                        DocumentsContract.buildDocumentUriUsingTree(tree, currentId);
                Uri created = DocumentsContract.createDocument(
                        context.getContentResolver(), parentUri,
                        DocumentsContract.Document.MIME_TYPE_DIR, part);
                if (created == null) {
                    return null;
                }
                childId = DocumentsContract.getDocumentId(created);
            }
            currentId = childId;
        }
        return currentId;
    }

    private static Cursor children(Context context, Uri tree, String dirId) {
        Uri childrenUri =
                DocumentsContract.buildChildDocumentsUriUsingTree(tree, dirId);
        return context.getContentResolver().query(
                childrenUri, PROJECTION, null, null, null);
    }

    private static String findChild(Context context, Uri tree,
                                    String dirId, String name) {
        Cursor cursor = children(context, tree, dirId);
        if (cursor == null) {
            return null;
        }
        try {
            while (cursor.moveToNext()) {
                String childName = cursor.getString(1);
                if (name.equals(childName)) {
                    return cursor.getString(0);
                }
            }
        } finally {
            cursor.close();
        }
        return null;
    }
}
