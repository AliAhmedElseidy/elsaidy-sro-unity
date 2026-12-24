package com.elsaidy.sromobile;

import android.content.ContentProvider;
import android.content.ContentValues;
import android.content.Context;
import android.database.Cursor;
import android.database.MatrixCursor;
import android.net.Uri;
import android.os.ParcelFileDescriptor;
import android.provider.OpenableColumns;

import java.io.File;
import java.io.FileNotFoundException;
import java.io.IOException;
import java.util.List;

/**
 * Dependency-free read-only ContentProvider serving downloaded update APKs
 * strictly from <externalFilesDir>/update/ or <filesDir>/update/.
 * Eliminates any androidx.core Gradle dependency in bare Unity 2022.3 LTS builds.
 */
public class UpdateFileProvider extends ContentProvider {
    private static final String[] DEFAULT_COLUMNS = {
        OpenableColumns.DISPLAY_NAME,
        OpenableColumns.SIZE
    };

    public static Uri getUriForFile(Context context, String authority, File file) {
        if (context == null || authority == null || file == null) {
            throw new IllegalArgumentException("Arguments must not be null");
        }
        try {
            File target = file.getCanonicalFile();
            File extDir = context.getExternalFilesDir(null);
            if (extDir != null) {
                File extUpdate = new File(extDir, "update").getCanonicalFile();
                if (isChildOf(extUpdate, target)) {
                    String rel = target.getPath().substring(extUpdate.getPath().length() + 1);
                    return buildContentUri(authority, "ext_updates", rel);
                }
            }
            File intUpdate = new File(context.getFilesDir(), "update").getCanonicalFile();
            if (isChildOf(intUpdate, target)) {
                String rel = target.getPath().substring(intUpdate.getPath().length() + 1);
                return buildContentUri(authority, "int_updates", rel);
            }
            throw new SecurityException("File path is outside allowed update directories");
        } catch (IOException ex) {
            throw new IllegalArgumentException("Failed to canonicalize file path", ex);
        }
    }

    private static boolean isChildOf(File root, File candidate) {
        String rootPrefix = root.getPath() + File.separator;
        return candidate.getPath().startsWith(rootPrefix);
    }

    private static Uri buildContentUri(String authority, String rootTag, String relPath) {
        String normalized = relPath.replace(File.separatorChar, '/');
        return new Uri.Builder()
            .scheme("content")
            .authority(authority)
            .appendPath(rootTag)
            .appendEncodedPath(Uri.encode(normalized, "/"))
            .build();
    }

    private File resolveFile(Uri uri) throws FileNotFoundException {
        Context context = getContext();
        if (context == null || uri == null) {
            throw new FileNotFoundException("Missing context or URI");
        }
        List<String> segments = uri.getPathSegments();
        if (segments == null || segments.size() < 2) {
            throw new FileNotFoundException("Invalid content URI");
        }

        String rootTag = segments.get(0);
        File baseDir;
        if ("ext_updates".equals(rootTag)) {
            File extDir = context.getExternalFilesDir(null);
            if (extDir == null) {
                throw new FileNotFoundException("External files dir unavailable");
            }
            baseDir = new File(extDir, "update");
        } else if ("int_updates".equals(rootTag)) {
            baseDir = new File(context.getFilesDir(), "update");
        } else {
            throw new FileNotFoundException("Unknown root tag: " + rootTag);
        }

        StringBuilder rel = new StringBuilder();
        for (int i = 1; i < segments.size(); i++) {
            String seg = segments.get(i);
            if (seg == null || seg.isEmpty() || ".".equals(seg) || "..".equals(seg)) {
                throw new FileNotFoundException("Invalid path segment");
            }
            if (i > 1) rel.append(File.separatorChar);
            rel.append(seg);
        }

        try {
            File canonicalRoot = baseDir.getCanonicalFile();
            File canonicalTarget = new File(canonicalRoot, rel.toString()).getCanonicalFile();
            if (!isChildOf(canonicalRoot, canonicalTarget) || !canonicalTarget.isFile()) {
                throw new FileNotFoundException("File not found or outside allowed directory");
            }
            return canonicalTarget;
        } catch (IOException ex) {
            throw new FileNotFoundException("Failed resolving file: " + ex.getMessage());
        }
    }

    @Override
    public boolean onCreate() {
        return true;
    }

    @Override
    public Cursor query(Uri uri, String[] projection, String selection, String[] selectionArgs, String sortOrder) {
        File file;
        try {
            file = resolveFile(uri);
        } catch (FileNotFoundException ex) {
            return null;
        }
        String[] cols = (projection != null && projection.length > 0) ? projection : DEFAULT_COLUMNS;
        MatrixCursor cursor = new MatrixCursor(cols, 1);
        Object[] row = new Object[cols.length];
        for (int i = 0; i < cols.length; i++) {
            if (OpenableColumns.DISPLAY_NAME.equals(cols[i])) {
                row[i] = file.getName();
            } else if (OpenableColumns.SIZE.equals(cols[i])) {
                row[i] = file.length();
            }
        }
        cursor.addRow(row);
        return cursor;
    }

    @Override
    public String getType(Uri uri) {
        try {
            File file = resolveFile(uri);
            String name = file.getName().toLowerCase();
            if (name.endsWith(".apk")) {
                return "application/vnd.android.package-archive";
            }
            return "application/octet-stream";
        } catch (FileNotFoundException ex) {
            return "application/octet-stream";
        }
    }

    @Override
    public ParcelFileDescriptor openFile(Uri uri, String mode) throws FileNotFoundException {
        if (mode == null || !mode.equals("r")) {
            throw new SecurityException("Read-only provider");
        }
        File file = resolveFile(uri);
        return ParcelFileDescriptor.open(file, ParcelFileDescriptor.MODE_READ_ONLY);
    }

    @Override
    public Uri insert(Uri uri, ContentValues values) {
        throw new UnsupportedOperationException("Read-only provider");
    }

    @Override
    public int delete(Uri uri, String selection, String[] selectionArgs) {
        throw new UnsupportedOperationException("Read-only provider");
    }

    @Override
    public int update(Uri uri, ContentValues values, String selection, String[] selectionArgs) {
        throw new UnsupportedOperationException("Read-only provider");
    }
}
