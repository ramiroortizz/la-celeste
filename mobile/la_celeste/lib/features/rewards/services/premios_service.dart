import '../../../core/network/api_client.dart';
import '../../../shared/models/canje_resultado.dart';
import '../../../shared/models/premio.dart';

class PremiosService {
  PremiosService(this._api);

  final ApiClient _api;

  Future<List<Premio>> listar() async {
    final data = await _api.get('/api/premios') as List<dynamic>;
    return data
        .map((e) => Premio.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<CanjeResultado> canjear({
    required String premioId,
    required String idempotencyKey,
  }) async {
    final data = await _api.post(
      '/api/canjes',
      body: {'premioId': premioId, 'idempotencyKey': idempotencyKey},
    ) as Map<String, dynamic>;

    return CanjeResultado.fromJson(data);
  }
}