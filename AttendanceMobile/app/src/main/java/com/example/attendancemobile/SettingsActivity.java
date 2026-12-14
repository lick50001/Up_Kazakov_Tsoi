package com.example.attendancemobile;

import android.content.Intent;
import android.os.Bundle;
import android.widget.Button;
import android.widget.TextView;
import android.widget.Toast;
import androidx.appcompat.app.AlertDialog;
import androidx.appcompat.app.AppCompatActivity;

public class SettingsActivity extends AppCompatActivity {
    private SessionManager session;
    private TextView deviceIdTextView;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        setContentView(R.layout.activity_settings);

        session = new SessionManager(this);

        TextView studentNameTextView = findViewById(R.id.studentNameTextView);
        deviceIdTextView = findViewById(R.id.deviceIdTextView);
        Button backButton = findViewById(R.id.backButton);
        Button switchAccountButton = findViewById(R.id.switchAccountButton);

        studentNameTextView.setText(session.getStudentName());
        updateDeviceIdLabel();

        backButton.setOnClickListener(v -> finish());
        switchAccountButton.setOnClickListener(v -> switchAccount());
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
}