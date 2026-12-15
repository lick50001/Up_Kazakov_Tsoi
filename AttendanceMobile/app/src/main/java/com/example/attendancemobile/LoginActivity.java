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
    // Укажи актуальный Dev Tunnel URL именно от AttendanceApi (порт 7230)
    public static final String BASE_URL = "https://9qgkrmv3-7230.euw.devtunnels.ms/";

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
        String login = loginEditText.getText().toString().trim();
        String password = passwordEditText.getText().toString();

        if (login.isEmpty() || password.isEmpty()) {
            showError("Введите логин и пароль.");
            return;
        }

        errorTextView.setVisibility(View.GONE);
        loginButton.setEnabled(false);

        int studentId = 1;
        String deviceId = session.getDeviceId();

        try {
            JSONObject json = new JSONObject();
            json.put("idStudent", studentId);
            json.put("deviceId", deviceId);

            RequestBody body = RequestBody.create(
                    json.toString(),
                    MediaType.get("application/json; charset=utf-8")
            );

            Request request = new Request.Builder()
                    .url(BASE_URL + "api/Auth/student/bind-device")
                    .addHeader("X-Tunnel-Skip-AntiPhishing-Page", "true")
                    .post(body)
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
                    String msg = response.body() != null ? response.body().string() : "";
                    runOnUiThread(() -> {
                        loginButton.setEnabled(true);
                        if (response.isSuccessful()) {
                            session.saveSession(studentId, login);
                            openMain();
                        } else {
                            showError("Ошибка привязки устройства (" + response.code() + "): " + msg);
                        }
                    });
                }
            });
        } catch (Exception e) {
            loginButton.setEnabled(true);
            showError("Ошибка: " + e.getMessage());
        }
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