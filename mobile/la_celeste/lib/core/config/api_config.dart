import 'package:flutter/foundation.dart';

class ApiConfig {
  ApiConfig._();

  static const String _override = String.fromEnvironment('API_BASE_URL');

  static String get baseUrl {
    if (_override.isNotEmpty) {
      return _override;
    }

    if (kIsWeb) {
      return 'http://localhost:5080';
    }

    return defaultTargetPlatform == TargetPlatform.android
        ? 'http://10.0.2.2:5080'
        : 'http://localhost:5080';
  }
}