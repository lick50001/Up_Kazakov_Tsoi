package com.example.attendancemobile;

import android.content.Intent;
import android.graphics.Color;
import android.os.Bundle;
import android.widget.Button;
import android.widget.TextView;
import androidx.activity.result.ActivityResultLauncher;
import androidx.appcompat.app.AppCompatActivity;
import com.journeyapps.barcodescanner.ScanContract;
import com.journeyapps.barcodescanner.ScanOptions;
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
    private SessionManager session;
    private TextView statusTextView;
    private final OkHttpClient client = new OkHttpClient();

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
            JSONObject json = new JSONObject();
            json.put("token", qrPayload.trim());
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
                    String msg = response.body() != null ? response.body().string() : "";
                    runOnUiThread(() -> {
                        if (response.isSuccessful()) {
                            statusTextView.setTextColor(Color.parseColor("#16A34A"));
                            statusTextView.setText("Отметка успешно принята!");
                        } else {
                            statusTextView.setTextColor(Color.parseColor("#DC2626"));
                            statusTextView.setText(msg.isEmpty()
                                            ? "Код недействителен или истёк (HTTP " + response.code() + ")"
                                            : msg);
                        }
                    });
                }
            });
        } catch (Exception e) {
            statusTextView.setTextColor(Color.parseColor("#DC2626"));
            statusTextView.setText("Ошибка: " + e.getMessage());
        }
    }
}