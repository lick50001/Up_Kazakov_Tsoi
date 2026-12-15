package com.example.attendancemobile;

import android.content.Intent;
import android.os.Bundle;
import android.view.View;
import android.widget.Button;
import android.widget.EditText;
import android.widget.TextView;
import androidx.appcompat.app.AppCompatActivity;

public class LoginActivity extends AppCompatActivity {
    public static final String BASE_URL = "https://9qgkrmv3-7230.euw.devtunnels.ms/";

    private EditText loginEditText;
    private EditText passwordEditText;
    private TextView errorTextView;
    private Button loginButton;
    private SessionManager session;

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

        session.saveSession(1, login);
        openMain();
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