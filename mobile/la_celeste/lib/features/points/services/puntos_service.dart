import '../../../core/network/api_client.dart';
import '../../../shared/models/historial_puntos.dart';

class PuntosService {
  PuntosService(this._api);

  final ApiClient _api;

  Future<HistorialPuntos> historial({int pagina = 1, int tamano = 20}) async {
    final data = await _api.get(
      '/api/puntos/historial',
      query: {'pagina': '$pagina', 'tamano': '$tamano'},
    ) as Map<String, dynamic>;

    return HistorialPuntos.fromJson(data);
  }
}