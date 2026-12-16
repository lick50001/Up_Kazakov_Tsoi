package com.example.attendancemobile;

import android.content.Intent;
import android.graphics.Bitmap;
import android.graphics.BitmapFactory;
import android.graphics.Canvas;
import android.graphics.Paint;
import android.graphics.PorterDuff;
import android.graphics.PorterDuffXfermode;
import android.graphics.Rect;
import android.os.Bundle;
import android.util.Base64;
import android.view.View;
import android.widget.Button;
import android.widget.EditText;
import android.widget.ImageView;
import android.widget.ProgressBar;
import android.widget.TextView;
import androidx.appcompat.app.AppCompatActivity;
import org.json.JSONArray;
import org.json.JSONObject;
import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.security.SecureRandom;
import java.security.cert.X509Certificate;
import java.util.UUID;
import java.util.concurrent.TimeUnit;
import java.util.regex.Matcher;
import java.util.regex.Pattern;
import javax.net.ssl.SSLContext;
import javax.net.ssl.TrustManager;
import javax.net.ssl.X509TrustManager;
import okhttp3.Call;
import okhttp3.Callback;
import okhttp3.MediaType;
import okhttp3.OkHttpClient;
import okhttp3.Request;
import okhttp3.RequestBody;
import okhttp3.Response;

public class SettingsActivity extends AppCompatActivity {
    private static final String GIGACHAT_CLIENT_ID = "01a23770-7a6a-7b60-9c20-c7dfb9e9b841";
    private static final String GIGACHAT_CLIENT_SECRET = "MDFhMjM3NzAtN2E2YS03YjYwLTljMjAtYzdkZmI5ZTliODQxOjVkMDZkZDBjLTA0MjItNGViOS04MGNhLTU1NTEwM2YyNzM5NQ==";
    private static final String GIGACHAT_SCOPE = "GIGACHAT_API_PERS";

    private static final String GIGACHAT_OAUTH_URL = "https://ngw.devices.sberbank.ru:9443/api/v2/oauth";
    private static final String GIGACHAT_CHAT_URL = "https://gigachat.devices.sberbank.ru/api/v1/chat/completions";
    private static final String GIGACHAT_FILES_URL = "https://gigachat.devices.sberbank.ru/api/v1/files/";
    private static final MediaType JSON_MEDIA = MediaType.get("application/json; charset=utf-8");
    private static final MediaType FORM_MEDIA = MediaType.get("application/x-www-form-urlencoded");

    private SessionManager session;
    private TextView deviceIdTextView;
    private ImageView avatarImageView;
    private EditText avatarPromptEditText;
    private Button generateAvatarButton;
    private ProgressBar avatarProgressBar;
    private TextView avatarStatusTextView;

    private OkHttpClient gigaClient;
    private String cachedAccessToken = null;
    private long tokenExpiresAtMs = 0;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.activity_settings);

        session = new SessionManager(this);
        gigaClient = createGigaChatClient();

        TextView studentNameTextView = findViewById(R.id.studentNameTextView);
        deviceIdTextView = findViewById(R.id.deviceIdTextView);
        avatarImageView = findViewById(R.id.avatarImageView);
        avatarPromptEditText = findViewById(R.id.avatarPromptEditText);
        generateAvatarButton = findViewById(R.id.generateAvatarButton);
        avatarProgressBar = findViewById(R.id.avatarProgressBar);
        avatarStatusTextView = findViewById(R.id.avatarStatusTextView);
        Button backButton = findViewById(R.id.backButton);
        Button switchAccountButton = findViewById(R.id.switchAccountButton);

        studentNameTextView.setText(session.getStudentName());
        updateDeviceIdLabel();
        loadSavedAvatar();

        backButton.setOnClickListener(v -> finish());
        switchAccountButton.setOnClickListener(v -> switchAccount());
        generateAvatarButton.setOnClickListener(v -> startGigaChatAvatarGeneration());
    }

    private void updateDeviceIdLabel() {
        deviceIdTextView.setText("ID устройства: " + session.getDeviceId());
    }

    private void switchAccount() {
        session.logout();
        Intent intent = new Intent(this, LoginActivity.class);
        intent.setFlags(Intent.FLAG_ACTIVITY_NEW_TASK | Intent.FLAG_ACTIVITY_CLEAR_TASK);
        startActivity(intent);
        finish();
    }

    private void startGigaChatAvatarGeneration() {
        if (GIGACHAT_CLIENT_SECRET.isEmpty() || GIGACHAT_CLIENT_SECRET.equals("YOUR_CLIENT_SECRET")) {
            avatarStatusTextView.setText("Вставь Client ID и ключ GigaChat в SettingsActivity.java");
            return;
        }

        String userPrompt = avatarPromptEditText.getText().toString().trim();
        String finalPrompt = userPrompt.isEmpty()
                ? "Нарисуй стильную 3D-аватарку студента в минималистичном стиле, квадратный портрет по центру"
                : "Нарисуй аватарку: " + userPrompt + ". Стильный портрет по центру без текста";

        setLoadingState(true, "Подключаюсь к GigaChat...");

        if (cachedAccessToken != null && System.currentTimeMillis() < tokenExpiresAtMs - 60_000) {
            requestImageGeneration(cachedAccessToken, finalPrompt);
        } else {
            fetchGigaChatToken(finalPrompt);
        }
    }

    private void fetchGigaChatToken(String prompt) {
        String basicAuth = buildBasicAuthCredentials();

        RequestBody body = RequestBody.create("scope=" + GIGACHAT_SCOPE, FORM_MEDIA);
        Request request = new Request.Builder()
                .url(GIGACHAT_OAUTH_URL)
                .addHeader("Authorization", "Basic " + basicAuth)
                .addHeader("RqUID", UUID.randomUUID().toString())
                .addHeader("Accept", "application/json")
                .post(body)
                .build();

        gigaClient.newCall(request).enqueue(new Callback() {
            @Override
            public void onFailure(Call call, IOException e) {
                finishWithError("Ошибка сети (OAuth): " + e.getMessage());
            }

            @Override
            public void onResponse(Call call, Response response) throws IOException {
                String raw = response.body() != null ? response.body().string() : "";
                if (!response.isSuccessful()) {
                    finishWithError("Ошибка авторизации GigaChat (" + response.code() + "): " + raw);
                    return;
                }

                try {
                    JSONObject json = new JSONObject(raw);
                    cachedAccessToken = json.getString("access_token");
                    long expiresAt = json.optLong("expires_at", System.currentTimeMillis() + 25 * 60 * 1000L);
                    tokenExpiresAtMs = expiresAt < 10_000_000_000L ? expiresAt * 1000L : expiresAt;

                    runOnUiThread(() -> avatarStatusTextView.setText("GigaChat рисует аватарку..."));
                    requestImageGeneration(cachedAccessToken, prompt);
                } catch (Exception e) {
                    finishWithError("Ошибка разбора токена: " + e.getMessage());
                }
            }
        });
    }

    private void requestImageGeneration(String accessToken, String prompt) {
        try {
            JSONArray messages = new JSONArray();
            messages.put(new JSONObject()
                    .put("role", "system")
                    .put("content", "Ты — художник. Всегда создавай изображение по запросу пользователя."));
            messages.put(new JSONObject()
                    .put("role", "user")
                    .put("content", prompt));

            JSONObject payload = new JSONObject();
            payload.put("model", "GigaChat");
            payload.put("messages", messages);
            payload.put("function_call", "auto");

            Request request = new Request.Builder()
                    .url(GIGACHAT_CHAT_URL)
                    .addHeader("Authorization", "Bearer " + accessToken)
                    .addHeader("Accept", "application/json")
                    .post(RequestBody.create(payload.toString(), JSON_MEDIA))
                    .build();

            gigaClient.newCall(request).enqueue(new Callback() {
                @Override
                public void onFailure(Call call, IOException e) {
                    finishWithError("Ошибка сети (генерация): " + e.getMessage());
                }

                @Override
                public void onResponse(Call call, Response response) throws IOException {
                    String raw = response.body() != null ? response.body().string() : "";
                    if (!response.isSuccessful()) {
                        if (response.code() == 401) {
                            cachedAccessToken = null;
                        }
                        finishWithError("Ошибка GigaChat (" + response.code() + "): " + raw);
                        return;
                    }

                    try {
                        JSONObject json = new JSONObject(raw);
                        String content = json.getJSONArray("choices")
                                .getJSONObject(0)
                                .getJSONObject("message")
                                .optString("content", "");

                        Matcher matcher = Pattern.compile("src=\"([^\"]+)\"").matcher(content);
                        if (!matcher.find()) {
                            finishWithError("GigaChat не вернул картинку: " + content);
                            return;
                        }

                        String fileId = matcher.group(1);
                        runOnUiThread(() -> avatarStatusTextView.setText("Загружаю аватарку..."));
                        downloadGeneratedImage(accessToken, fileId);
                    } catch (Exception e) {
                        finishWithError("Ошибка ответа GigaChat: " + e.getMessage());
                    }
                }
            });
        } catch (Exception e) {
            finishWithError("Ошибка запроса: " + e.getMessage());
        }
    }

    private void downloadGeneratedImage(String accessToken, String fileId) {
        Request request = new Request.Builder()
                .url(GIGACHAT_FILES_URL + fileId + "/content")
                .addHeader("Authorization", "Bearer " + accessToken)
                .addHeader("Accept", "application/jpg")
                .get()
                .build();

        gigaClient.newCall(request).enqueue(new Callback() {
            @Override
            public void onFailure(Call call, IOException e) {
                finishWithError("Ошибка скачивания картинки: " + e.getMessage());
            }

            @Override
            public void onResponse(Call call, Response response) throws IOException {
                if (!response.isSuccessful() || response.body() == null) {
                    finishWithError("Не удалось скачать файл (" + response.code() + ")");
                    return;
                }

                byte[] imageBytes = response.body().bytes();
                Bitmap rawBitmap = BitmapFactory.decodeByteArray(imageBytes, 0, imageBytes.length);
                if (rawBitmap == null) {
                    finishWithError("Не удалось декодировать изображение.");
                    return;
                }

                Bitmap circularBitmap = cropToCircle(rawBitmap);
                saveAvatarLocally(circularBitmap);

                runOnUiThread(() -> {
                    avatarImageView.setImageBitmap(circularBitmap);
                    setLoadingState(false, "Аватарка обновлена!");
                });
            }
        });
    }

    private String buildBasicAuthCredentials() {
        String secret = GIGACHAT_CLIENT_SECRET.trim();
        String clientId = GIGACHAT_CLIENT_ID.trim();

        try {
            String decoded = new String(Base64.decode(secret, Base64.DEFAULT), StandardCharsets.UTF_8);
            if (decoded.contains(":")) {
                return secret;
            }
        } catch (Exception ignored) {
        }

        String combined = clientId + ":" + secret;
        return Base64.encodeToString(combined.getBytes(StandardCharsets.UTF_8), Base64.NO_WRAP);
    }

    private OkHttpClient createGigaChatClient() {
        try {
            TrustManager[] trustAllCerts = new TrustManager[]{
                    new X509TrustManager() {
                        @Override
                        public void checkClientTrusted(X509Certificate[] chain, String authType) {
                        }

                        @Override
                        public void checkServerTrusted(X509Certificate[] chain, String authType) {
                        }

                        @Override
                        public X509Certificate[] getAcceptedIssuers() {
                            return new X509Certificate[0];
                        }
                    }
            };

            SSLContext sslContext = SSLContext.getInstance("TLS");
            sslContext.init(null, trustAllCerts, new SecureRandom());

            return new OkHttpClient.Builder()
                    .sslSocketFactory(sslContext.getSocketFactory(), (X509TrustManager) trustAllCerts[0])
                    .hostnameVerifier((hostname, sslSession) -> true)
                    .connectTimeout(20, TimeUnit.SECONDS)
                    .readTimeout(60, TimeUnit.SECONDS)
                    .writeTimeout(20, TimeUnit.SECONDS)
                    .build();
        } catch (Exception e) {
            return new OkHttpClient.Builder()
                    .connectTimeout(20, TimeUnit.SECONDS)
                    .readTimeout(60, TimeUnit.SECONDS)
                    .build();
        }
    }

    private void setLoadingState(boolean loading, String statusText) {
        generateAvatarButton.setEnabled(!loading);
        avatarProgressBar.setVisibility(loading ? View.VISIBLE : View.GONE);
        avatarStatusTextView.setText(statusText);
    }

    private void finishWithError(String errorText) {
        runOnUiThread(() -> setLoadingState(false, errorText));
    }

    private File getAvatarFile() {
        return new File(getFilesDir(), "avatar_" + session.getStudentId() + ".png");
    }

    private void saveAvatarLocally(Bitmap bitmap) {
        try (FileOutputStream fos = new FileOutputStream(getAvatarFile())) {
            bitmap.compress(Bitmap.CompressFormat.PNG, 100, fos);
        } catch (IOException ignored) {
        }
    }

    private void loadSavedAvatar() {
        File file = getAvatarFile();
        if (file.exists()) {
            Bitmap saved = BitmapFactory.decodeFile(file.getAbsolutePath());
            if (saved != null) {
                avatarImageView.setImageBitmap(saved);
            }
        }
    }

    private Bitmap cropToCircle(Bitmap source) {
        int size = Math.min(source.getWidth(), source.getHeight());
        int x = (source.getWidth() - size) / 2;
        int y = (source.getHeight() - size) / 2;

        Bitmap squared = Bitmap.createBitmap(source, x, y, size, size);
        Bitmap output = Bitmap.createBitmap(size, size, Bitmap.Config.ARGB_8888);

        Canvas canvas = new Canvas(output);
        Paint paint = new Paint(Paint.ANTI_ALIAS_FLAG);
        Rect rect = new Rect(0, 0, size, size);

        canvas.drawCircle(size / 2f, size / 2f, size / 2f, paint);
        paint.setXfermode(new PorterDuffXfermode(PorterDuff.Mode.SRC_IN));
        canvas.drawBitmap(squared, rect, rect, paint);

        return output;
    }
}