import 'package:flutter_test/flutter_test.dart';

import 'package:la_celeste/core/network/api_client.dart';
import 'package:la_celeste/features/auth/services/auth_service.dart';
import 'package:la_celeste/main.dart';

void main() {
  testWidgets('Muestra el login cuando no hay sesion', (tester) async {
    final authService = AuthService(ApiClient());

    await tester.pumpWidget(
      LaCelesteApp(authService: authService, haySesion: false),
    );
    await tester.pump();

    expect(find.text('La Celeste'), findsWidgets);
    expect(find.text('Ingresar'), findsOneWidget);
  });
}
