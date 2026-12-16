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
import android.view.View;
import android.widget.Button;
import android.widget.EditText;
import android.widget.ImageView;
import android.widget.ProgressBar;
import android.widget.TextView;
import androidx.appcompat.app.AppCompatActivity;
import java.io.File;
import java.io.FileOutputStream;
import java.io.IOException;
import java.net.URLEncoder;
import java.util.Random;
import java.util.concurrent.TimeUnit;
import okhttp3.Call;
import okhttp3.Callback;
import okhttp3.OkHttpClient;
import okhttp3.Request;
import okhttp3.Response;

public class SettingsActivity extends AppCompatActivity {
    private SessionManager session;
    private TextView deviceIdTextView;
    private ImageView avatarImageView;
    private EditText avatarPromptEditText;
    private Button generateAvatarButton;
    private ProgressBar avatarProgressBar;
    private TextView avatarStatusTextView;

    private final OkHttpClient aiClient = new OkHttpClient.Builder()
            .connectTimeout(20, TimeUnit.SECONDS)
            .readTimeout(45, TimeUnit.SECONDS)
            .build();

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.activity_settings);

        session = new SessionManager(this);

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
        generateAvatarButton.setOnClickListener(v -> generateAiAvatar());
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

    private void generateAiAvatar() {
        String userPrompt = avatarPromptEditText.getText().toString().trim();
        String fullPrompt = userPrompt.isEmpty()
                ? "stylized modern 3d student avatar portrait, vibrant lighting, minimal background"
                : "avatar portrait, " + userPrompt + ", high quality, centered face";

        generateAvatarButton.setEnabled(false);
        avatarProgressBar.setVisibility(View.VISIBLE);
        avatarStatusTextView.setText("Нейросеть рисует аватарку...");

        try {
            String encodedPrompt = URLEncoder.encode(fullPrompt, "UTF-8");
            int seed = new Random().nextInt(999999);
            String url = "https://image.pollinations.ai/prompt/" + encodedPrompt
                    + "?width=512&height=512&nologo=true&seed=" + seed;

            Request request = new Request.Builder()
                    .url(url)
                    .get()
                    .build();

            aiClient.newCall(request).enqueue(new Callback() {


                @Override
                public void onFailure(Call call, IOException e) {
                    runOnUiThread(() -> {
                        generateAvatarButton.setEnabled(true);
                        avatarProgressBar.setVisibility(View.GONE);
                        avatarStatusTextView.setText("Ошибка сети: " + e.getMessage());
                    });
                }

                @Override
                public void onResponse(Call call, Response response) throws IOException {
                    if (!response.isSuccessful() || response.body() == null) {
                        runOnUiThread(() -> {
                            generateAvatarButton.setEnabled(true);
                            avatarProgressBar.setVisibility(View.GONE);
                            avatarStatusTextView.setText("Ошибка генерации (HTTP " + response.code() + ")");
                        });
                        return;
                    }

                    byte[] imageBytes = response.body().bytes();
                    Bitmap rawBitmap = BitmapFactory.decodeByteArray(imageBytes, 0, imageBytes.length);

                    if (rawBitmap == null) {
                        runOnUiThread(() -> {
                            generateAvatarButton.setEnabled(true);
                            avatarProgressBar.setVisibility(View.GONE);
                            avatarStatusTextView.setText("Не удалось загрузить картинку.");
                        });
                        return;
                    }

                    Bitmap circularBitmap = cropToCircle(rawBitmap);
                    saveAvatarLocally(circularBitmap);

                    runOnUiThread(() -> {
                        avatarImageView.setImageBitmap(circularBitmap);
                        generateAvatarButton.setEnabled(true);
                        avatarProgressBar.setVisibility(View.GONE);
                        avatarStatusTextView.setText("Аватарка обновлена!");
                    });
                }
            });
        } catch (Exception e) {
            generateAvatarButton.setEnabled(true);
            avatarProgressBar.setVisibility(View.GONE);
            avatarStatusTextView.setText("Ошибка: " + e.getMessage());
        }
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