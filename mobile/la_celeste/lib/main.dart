import 'package:flutter/material.dart';

import 'core/network/api_client.dart';
import 'core/theme/app_theme.dart';
import 'features/auth/screens/login_screen.dart';
import 'features/auth/services/auth_service.dart';
import 'features/home/screens/home_screen.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();

  final api = ApiClient();
  await api.cargarToken();

  final authService = AuthService(api);

  runApp(LaCelesteApp(authService: authService, haySesion: api.tieneSesion));
}

class LaCelesteApp extends StatelessWidget {
  const LaCelesteApp({
    super.key,
    required this.authService,
    required this.haySesion,
  });

  final AuthService authService;
  final bool haySesion;

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'La Celeste',
      debugShowCheckedModeBanner: false,
      theme: AppTheme.claro,
      home: haySesion
          ? HomeScreen(authService: authService)
          : LoginScreen(authService: authService),
    );
  }
}