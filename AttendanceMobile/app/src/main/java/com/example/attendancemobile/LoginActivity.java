package com.example.attendancemobile;

import android.content.Intent;
import android.os.Bundle;
import android.view.View;
import android.widget.Button;
import android.widget.EditText;
import android.widget.TextView;
import androidx.appcompat.app.AppCompatActivity;
import org.json.JSONObject;
import java.io.IOException;
import okhttp3.Call;
import okhttp3.Callback;
import okhttp3.MediaType;
import okhttp3.OkHttpClient;
import okhttp3.Request;
import okhttp3.RequestBody;
import okhttp3.Response;

public class LoginActivity extends AppCompatActivity {
    public static final String BASE_URL = "https://9qgkrmv3-7230.euw.devtunnels.ms/";
    public static final String STUDENTS_API_URL = "https://r9qndlvs-5080.euw.devtunnels.ms/";
    public static final String SCHEDULE_API_URL = "https://15f4lggn-7079.eun1.devtunnels.ms/";

    private static final MediaType JSON_MEDIA = MediaType.get("application/json; charset=utf-8");

    private EditText loginEditText;
    private EditText passwordEditText;
    private TextView errorTextView;
    private Button loginButton;
    private SessionManager session;
    private final OkHttpClient client = new OkHttpClient();

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);

        session = new SessionManager(this);
        if (session.isLoggedIn()) {
            openMain();
            return;
        }

        setContentView(R.layout.activity_login);

        loginEditText = findViewById(R.id.loginEditText);
        passwordEditText = findViewById(R.id.passwordEditText);
        errorTextView = findViewById(R.id.errorTextView);
        loginButton = findViewById(R.id.loginButton);

        loginButton.setOnClickListener(v -> attemptLogin());
    }

    private void attemptLogin() {
        String email = loginEditText.getText().toString().trim();
        String password = passwordEditText.getText().toString();

        if (email.isEmpty() || password.isEmpty()) {
            showError("Введите email и пароль.");
            return;
        }

        errorTextView.setVisibility(View.GONE);
        loginButton.setEnabled(false);

        verifyStudent(email, password);
    }

    private void verifyStudent(String email, String password) {
        try {
            JSONObject json = new JSONObject();
            json.put("email", email);
            json.put("password", password);

            Request request = new Request.Builder()
                    .url(STUDENTS_API_URL + "api/Students/verify-dormitory")
                    .addHeader("X-Tunnel-Skip-AntiPhishing-Page", "true")
                    .post(RequestBody.create(json.toString(), JSON_MEDIA))
                    .build();

            client.newCall(request).enqueue(new Callback() {
                @Override
                public void onFailure(Call call, IOException e) {
                    runOnUiThread(() -> {
                        loginButton.setEnabled(true);
                        showError("Ошибка сети (сервис студентов): " + e.getMessage());
                    });
                }

                @Override
                public void onResponse(Call call, Response response) throws IOException {
                    String rawBody = response.body() != null ? response.body().string() : "";
                    if (!response.isSuccessful()) {
                        String errorMsg = extractErrorMessage(rawBody, response.code());
                        runOnUiThread(() -> {
                            loginButton.setEnabled(true);
                            showError(errorMsg);
                        });
                        return;
                    }

                    try {
                        JSONObject resJson = new JSONObject(rawBody);
                        int studentId = resJson.getInt("id");
                        String fullName = resJson.optString("fullName", email);
                        bindDeviceAndFinish(studentId, fullName);


                    } catch (Exception e) {
                        runOnUiThread(() -> {
                            loginButton.setEnabled(true);
                            showError("Некорректный ответ сервера студентов.");
                        });
                    }
                }
            });
        } catch (Exception e) {
            loginButton.setEnabled(true);
            showError("Ошибка: " + e.getMessage());
        }
    }

    private void bindDeviceAndFinish(int studentId, String fullName) {
        try {
            JSONObject json = new JSONObject();
            json.put("idStudent", studentId);
            json.put("deviceId", session.getDeviceId());

            Request request = new Request.Builder()
                    .url(BASE_URL + "api/Auth/student/bind-device")
                    .addHeader("X-Tunnel-Skip-AntiPhishing-Page", "true")
                    .post(RequestBody.create(json.toString(), JSON_MEDIA))
                    .build();

            client.newCall(request).enqueue(new Callback() {
                @Override
                public void onFailure(Call call, IOException e) {
                    runOnUiThread(() -> {
                        loginButton.setEnabled(true);
                        showError("Ошибка сети при привязке устройства: " + e.getMessage());
                    });
                }

                @Override
                public void onResponse(Call call, Response response) throws IOException {
                    String rawBody = response.body() != null ? response.body().string() : "";
                    runOnUiThread(() -> {
                        loginButton.setEnabled(true);
                        if (response.isSuccessful()) {
                            session.saveSession(studentId, fullName);
                            openMain();
                        } else {
                            showError("Ошибка привязки устройства (" + response.code() + "): " + rawBody);
                        }
                    });
                }
            });
        } catch (Exception e) {
            loginButton.setEnabled(true);
            showError("Ошибка: " + e.getMessage());
        }
    }

    private String extractErrorMessage(String rawBody, int code) {
        try {
            JSONObject err = new JSONObject(rawBody);
            String msg = err.optString("message", "");
            if (!msg.isEmpty()) return msg;
        } catch (Exception ignored) {
        }
        if (code == 401 || code == 403) {
            return "Неверный email или пароль, либо вы не являетесь студентом.";
        }
        return "Ошибка входа (" + code + ")";
    }

    private void showError(String text) {
        errorTextView.setText(text);
        errorTextView.setVisibility(View.VISIBLE);
    }

    private void openMain() {
        startActivity(new Intent(this, MainActivity.class));
        finish();
    }
}