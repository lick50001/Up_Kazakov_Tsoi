package com.example.attendancemobile;

import android.content.Context;
import android.content.SharedPreferences;
import java.util.UUID;

public class SessionManager {
    private static final String PREF_NAME = "attendance_prefs";
    private static final String KEY_STUDENT_ID = "student_id";
    private static final String KEY_STUDENT_NAME = "student_name";
    private static final String KEY_DEVICE_ID = "device_id";

    private final SharedPreferences prefs;

    public SessionManager(Context context) {
        prefs = context.getSharedPreferences(PREF_NAME, Context.MODE_PRIVATE);
        if (getDeviceId() == null) {
            resetDeviceId();
        }
    }

    public void saveSession(int studentId, String fullName) {
        prefs.edit()
                .putInt(KEY_STUDENT_ID, studentId)
                .putString(KEY_STUDENT_NAME, fullName)
                .apply();
    }

    public boolean isLoggedIn() {
        return prefs.contains(KEY_STUDENT_ID);
    }

    public int getStudentId() {
        return prefs.getInt(KEY_STUDENT_ID, -1);
    }

    public String getStudentName() {
        return prefs.getString(KEY_STUDENT_NAME, "Студент");
    }

    public String getDeviceId() {
        return prefs.getString(KEY_DEVICE_ID, null);
    }

    public String resetDeviceId() {
        String newId = UUID.randomUUID().toString();
        prefs.edit().putString(KEY_DEVICE_ID, newId).apply();
        return newId;
    }

    public void logout() {
        prefs.edit()
                .remove(KEY_STUDENT_ID)
                .remove(KEY_STUDENT_NAME)
                .apply();
    }
}