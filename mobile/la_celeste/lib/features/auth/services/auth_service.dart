import '../../../core/network/api_client.dart';
import '../../../shared/models/perfil.dart';
import '../models/sesion.dart';

class AuthService {
  AuthService(this._api);

  final ApiClient _api;

  ApiClient get api => _api;

  Future<Sesion> login(String email, String password) async {
    final data = await _api.post(
      '/api/auth/login',
      body: {'email': email.trim(), 'password': password},
    ) as Map<String, dynamic>;

    final sesion = Sesion.fromJson(data);
    await _api.guardarToken(sesion.accessToken);

    return sesion;
  }

  Future<Perfil> perfil() async {
    final data = await _api.get('/api/me') as Map<String, dynamic>;
    return Perfil.fromJson(data);
  }

  Future<void> cerrarSesion() => _api.guardarToken(null);

  bool get tieneSesion => _api.tieneSesion;
}