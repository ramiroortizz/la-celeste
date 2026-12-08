import 'package:flutter/material.dart';

class AppTheme {
  AppTheme._();

  static const Color _semilla = Color(0xFF8D4B2A);

  static ThemeData get claro => ThemeData(
        colorScheme: ColorScheme.fromSeed(seedColor: _semilla),
        useMaterial3: true,
        inputDecorationTheme: const InputDecorationTheme(
          border: OutlineInputBorder(),
        ),
        filledButtonTheme: FilledButtonThemeData(
          style: FilledButton.styleFrom(
            minimumSize: const Size.fromHeight(48),
          ),
        ),
      );
}