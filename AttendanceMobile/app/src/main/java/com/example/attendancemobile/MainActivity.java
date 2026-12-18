package com.example.attendancemobile;

import android.Manifest;
import android.app.NotificationChannel;
import android.app.NotificationManager;
import android.app.PendingIntent;
import android.content.Intent;
import android.content.pm.PackageManager;
import android.graphics.Color;
import android.os.Build;
import android.os.Bundle;
import android.os.Handler;
import android.os.Looper;
import android.widget.Button;
import android.widget.TextView;
import androidx.activity.result.ActivityResultLauncher;
import androidx.appcompat.app.AppCompatActivity;
import androidx.core.app.ActivityCompat;
import androidx.core.app.NotificationCompat;
import androidx.core.app.NotificationManagerCompat;
import androidx.core.content.ContextCompat;
import com.journeyapps.barcodescanner.ScanContract;
import com.journeyapps.barcodescanner.ScanOptions;
import org.json.JSONArray;
import org.json.JSONObject;
import java.io.IOException;
import okhttp3.Call;
import okhttp3.Callback;
import okhttp3.MediaType;
import okhttp3.OkHttpClient;
import okhttp3.Request;
import okhttp3.RequestBody;
import okhttp3.Response;

public class MainActivity extends AppCompatActivity {
    private static final String CHANNEL_ID = "attendance_check_channel";
    private static final int NOTIFICATION_ID = 1001;
    private static final int REQ_POST_NOTIFICATIONS = 2001;

    private SessionManager session;
    private TextView statusTextView;
    private final OkHttpClient client = new OkHttpClient();

    private final Handler pollHandler = new Handler(Looper.getMainLooper());
    private String lastNotifiedToken = "";
    private final Runnable pollRunnable = new Runnable() {
        @Override
        public void run() {
            checkPendingQrNotification();
            pollHandler.postDelayed(this, 3000);
        }
    };

    private final ActivityResultLauncher<ScanOptions> qrLauncher = registerForActivityResult(
            new ScanContract(),
            result -> {
                if (result.getContents() != null) {
                    sendQrAttendance(result.getContents());
                }
            }
    );

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.activity_main);

        session = new SessionManager(this);
        statusTextView = findViewById(R.id.statusTextView);
        Button scanQrButton = findViewById(R.id.scanQrButton);
        Button settingsButton = findViewById(R.id.settingsButton);

        scanQrButton.setOnClickListener(v -> startScanner());
        settingsButton.setOnClickListener(v ->
                startActivity(new Intent(this, SettingsActivity.class))
        );

        createNotificationChannel();
        requestNotificationPermissionIfNeeded();
        pollHandler.post(pollRunnable);
    }

    @Override
    protected void onDestroy() {
        super.onDestroy();
        pollHandler.removeCallbacks(pollRunnable);
    }

    private void startScanner() {
        ScanOptions options = new ScanOptions();
        options.setPrompt("Наведите камеру на QR-код пары");
        options.setBeepEnabled(true);
        options.setOrientationLocked(false);
        options.setDesiredBarcodeFormats(ScanOptions.QR_CODE);
        qrLauncher.launch(options);
    }

    private void sendQrAttendance(String qrPayload) {
        statusTextView.setTextColor(Color.parseColor("#6B7280"));
        statusTextView.setText("Отправка отметки...");

        try {
            String token = extractToken(qrPayload);

            JSONObject json = new JSONObject();
            json.put("token", token);
            json.put("idStudent", session.getStudentId());
            json.put("deviceId", session.getDeviceId());

            RequestBody body = RequestBody.create(
                    json.toString(),
                    MediaType.get("application/json; charset=utf-8")
            );

            Request request = new Request.Builder()
                    .url(LoginActivity.BASE_URL + "api/Qr/scan")
                    .addHeader("X-Tunnel-Skip-AntiPhishing-Page", "true")
                    .post(body)
                    .build();

            client.newCall(request).enqueue(new Callback() {
                @Override
                public void onFailure(Call call, IOException e) {
                    runOnUiThread(() -> {
                        statusTextView.setTextColor(Color.parseColor("#DC2626"));
                        statusTextView.setText("Ошибка сети: " + e.getMessage());
                    });
                }

                @Override
                public void onResponse(Call call, Response response) throws IOException {
                    String rawBody = response.body() != null ? response.body().string() : "";
                    if (!response.isSuccessful()) {
                        String cleanError = formatErrorMessage(rawBody, response.code());
                        runOnUiThread(() -> {
                            statusTextView.setTextColor(Color.parseColor("#DC2626"));
                            statusTextView.setText(cleanError);
                        });
                        return;
                    }

                    int idLesson = -1;
                    String checkInTime = "";
                    String lastUpdated = "";
                    boolean isRecovered = false;

                    try {
                        JSONObject res = new JSONObject(rawBody);
                        idLesson = res.optInt("idLesson", -1);
                        checkInTime = extractTime(res.optString("checkInTime", ""));
                        lastUpdated = extractTime(res.optString("lastUpdated", ""));
                        isRecovered = res.optBoolean("isRecovered", false);
                    } catch (Exception ignored) {
                    }

                    boolean isRepeat = isRecovered ||
                            (!checkInTime.isEmpty() && !lastUpdated.isEmpty() && !checkInTime.equals(lastUpdated));

                    String header = isRepeat ? "Повторная отметка принята!" : "Отметка успешно принята!";
                    String timeLine = isRepeat && !lastUpdated.isEmpty()
                            ? ("Время повторной отметки: " + lastUpdated)
                            : (!checkInTime.isEmpty() ? ("Время отметки: " + checkInTime) : "");

                    StringBuilder sb = new StringBuilder(header);
                    if (idLesson > 0) {
                        sb.append("\nПара #").append(idLesson);
                    }
                    if (!timeLine.isEmpty()) {
                        sb.append("\n").append(timeLine);
                    }

                    final String initialStatus = sb.toString();
                    final int finalLessonId = idLesson;
                    final String finalHeader = header;
                    final String finalTimeLine = timeLine;

                    runOnUiThread(() -> {
                        statusTextView.setTextColor(Color.parseColor("#16A34A"));
                        statusTextView.setText(initialStatus);
                    });

                    if (finalLessonId > 0) {
                        loadLessonDetails(finalLessonId, finalHeader, finalTimeLine);
                    }
                }
            });
        } catch (Exception e) {
            statusTextView.setTextColor(Color.parseColor("#DC2626"));
            statusTextView.setText("Ошибка: " + e.getMessage());
        }
    }

    private void loadLessonDetails(int idLesson, String header, String timeLine) {
        Request request = new Request.Builder()
                .url(LoginActivity.SCHEDULE_API_URL + "api/Schedule/" + idLesson)
                .addHeader("X-Tunnel-Skip-AntiPhishing-Page", "true")
                .get()
                .build();

        client.newCall(request).enqueue(new Callback() {
            @Override
            public void onFailure(Call call, IOException e) {


// Оставляем уже отображённый статус с ID пары
            }

            @Override
            public void onResponse(Call call, Response response) throws IOException {
                if (!response.isSuccessful() || response.body() == null) return;
                String raw = response.body().string();
                try {
                    JSONObject sch = new JSONObject(raw);
                    int numberPair = sch.optInt("numberPair", 0);
                    String disciplineName = "";

                    JSONArray teachers = sch.optJSONArray("scheduleTeachers");
                    if (teachers != null && teachers.length() > 0) {
                        JSONObject st = teachers.optJSONObject(0);
                        if (st != null) {
                            JSONObject ts = st.optJSONObject("teacherSubjects");
                            if (ts != null) {
                                JSONObject disc = ts.optJSONObject("disciplines");
                                if (disc != null) {
                                    String code = disc.optString("code", "").trim();
                                    String name = disc.optString("name", "").trim();
                                    disciplineName = !code.isEmpty() ? (code + " " + name).trim() : name;
                                }
                            }
                        }
                    }

                    StringBuilder detailed = new StringBuilder(header);
                    if (numberPair > 0) {
                        detailed.append("\nПара №").append(numberPair).append(" (ID ").append(idLesson).append(")");
                    } else {
                        detailed.append("\nПара #").append(idLesson);
                    }
                    if (!disciplineName.isEmpty()) {
                        detailed.append("\n").append(disciplineName);
                    }
                    if (!timeLine.isEmpty()) {
                        detailed.append("\n").append(timeLine);
                    }

                    final String updatedText = detailed.toString();
                    runOnUiThread(() -> {
                        statusTextView.setTextColor(Color.parseColor("#16A34A"));
                        statusTextView.setText(updatedText);
                    });
                } catch (Exception ignored) {
                }
            }
        });
    }

    private String extractToken(String qrPayload) {
        String trimmed = qrPayload != null ? qrPayload.trim() : "";
        if (trimmed.startsWith("{")) {
            try {
                JSONObject obj = new JSONObject(trimmed);
                String token = obj.optString("token", "");
                if (!token.isEmpty()) return token.trim();
            } catch (Exception ignored) {
            }
        }
        return trimmed;
    }

    private String extractTime(String isoDateTime) {
        if (isoDateTime == null || isoDateTime.isEmpty()) return "";
        int tIndex = isoDateTime.indexOf('T');
        String timePart = tIndex >= 0 ? isoDateTime.substring(tIndex + 1) : isoDateTime;
        int dotIndex = timePart.indexOf('.');
        if (dotIndex >= 0) timePart = timePart.substring(0, dotIndex);
        int plusIndex = timePart.indexOf('+');
        if (plusIndex >= 0) timePart = timePart.substring(0, plusIndex);
        int zIndex = timePart.indexOf('Z');
        if (zIndex >= 0) timePart = timePart.substring(0, zIndex);
        return timePart.trim();
    }

    private String formatErrorMessage(String rawBody, int httpCode) {
        if (rawBody == null || rawBody.trim().isEmpty()) {
            return "Код недействителен или истёк (HTTP " + httpCode + ")";
        }

        String trimmed = rawBody.trim();
        if (trimmed.startsWith("{")) {
            try {
                JSONObject err = new JSONObject(trimmed);
                String msg = err.optString("message", "");
                if (msg.isEmpty()) msg = err.optString("title", "");
                if (!msg.isEmpty()) return msg;
            } catch (Exception ignored) {
            }
        }

        // Убираем кавычки и обрезаем длинный стектрейс до первой строки
        int newLine = trimmed.indexOf('\n');
        if (newLine > 0) {
            trimmed = trimmed.substring(0, newLine).trim();
        }
        if (trimmed.startsWith("\"") && trimmed.endsWith("\"") && trimmed.length() >= 2) {
            trimmed = trimmed.substring(1, trimmed.length() - 1);
        }
        if (trimmed.length() > 180) {
            trimmed = trimmed.substring(0, 180) + "...";
        }
        return trimmed;
    }

    private void createNotificationChannel() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.O) {
            NotificationChannel channel = new NotificationChannel(
                    CHANNEL_ID,
                    "Проверка посещаемости",
                    NotificationManager.IMPORTANCE_HIGH
            );
            channel.setDescription("Уведомления о срочном сканировании QR-кода");
            channel.enableVibration(true);

            NotificationManager manager = getSystemService(NotificationManager.class);
            if (manager != null) {
                manager.createNotificationChannel(channel);
            }
        }
    }

    private void requestNotificationPermissionIfNeeded() {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU) {
            if (ContextCompat.checkSelfPermission(this, Manifest.permission.POST_NOTIFICATIONS)
                    != PackageManager.PERMISSION_GRANTED) {
                ActivityCompat.requestPermissions(
                        this,
                        new String[]{Manifest.permission.POST_NOTIFICATIONS},
                        REQ_POST_NOTIFICATIONS
                );
            }
        }
    }

    private void checkPendingQrNotification() {
        int studentId = session.getStudentId();
        if (studentId <= 0) return;

        Request request = new Request.Builder()
                .url(LoginActivity.BASE_URL + "api/Qr/pending-check/" + studentId)
                .addHeader("X-Tunnel-Skip-AntiPhishing-Page", "true")
                .get()
                .build();

        client.newCall(request).enqueue(new Callback() {
            @Override
            public void onFailure(Call call, IOException e) {
            }

            @Override
            public void onResponse(Call call, Response response) throws IOException {
                if (!response.isSuccessful() || response.body() == null) return;
                String body = response.body().string();
                try {
                    JSONObject json = new JSONObject(body);
                    boolean hasCheck = json.optBoolean("hasCheck", false);
                    if (!hasCheck) return;

                    String token = json.optString("token", "");
                    int idLesson = json.optInt("idLesson", -1);
                    int secondsLeft = json.optInt("secondsLeft", 30);

                    if (!token.isEmpty() && !token.equals(lastNotifiedToken)) {
                        lastNotifiedToken = token;
                        runOnUiThread(() -> showCheckPushNotification(idLesson, secondsLeft));
                    }
                } catch (Exception ignored) {
                }
            }
        });
    }

    private void showCheckPushNotification(int idLesson, int secondsLeft) {
        if (Build.VERSION.SDK_INT >= Build.VERSION_CODES.TIRAMISU &&
                ContextCompat.checkSelfPermission(this, Manifest.permission.POST_NOTIFICATIONS)
                        != PackageManager.PERMISSION_GRANTED) {
            return;
        }

        Intent intent = new Intent(this, MainActivity.class);
        intent.setFlags(Intent.FLAG_ACTIVITY_SINGLE_TOP | Intent.FLAG_ACTIVITY_CLEAR_TOP);
        PendingIntent pendingIntent = PendingIntent.getActivity(
                this,
                0,
                intent,
                PendingIntent.FLAG_UPDATE_CURRENT | PendingIntent.FLAG_IMMUTABLE
        );

        String title = idLesson > 0
                ? ("Проверка посещаемости (пара #" + idLesson + ")!")
                : "Проверка посещаемости!";

        NotificationCompat.Builder builder = new NotificationCompat.Builder(this, CHANNEL_ID)
                .setSmallIcon(android.R.drawable.ic_dialog_alert)
                .setContentTitle(title)
                .setContentText("Вас выбрали для проверки. Отсканируйте QR-код за " + secondsLeft + " сек!")
                .setPriority(NotificationCompat.PRIORITY_HIGH)
                .setDefaults(NotificationCompat.DEFAULT_ALL)
                .setAutoCancel(true)
                .setContentIntent(pendingIntent);

        NotificationManagerCompat.from(this).notify(NOTIFICATION_ID, builder.build());
    }
}