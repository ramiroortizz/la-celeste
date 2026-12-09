import '../../../core/network/api_client.dart';
import '../../../shared/models/mi_cupon.dart';

class CuponesService {
  CuponesService(this._api);

  final ApiClient _api;

  Future<List<MiCupon>> mios() async {
    final data = await _api.get('/api/cupones/mios') as List<dynamic>;
    return data
        .map((e) => MiCupon.fromJson(e as Map<String, dynamic>))
        .toList();
  }

  Future<MiCupon> usar(String clienteCuponId) async {
    final data = await _api.patch(
      '/api/cupones/mios/$clienteCuponId/usar',
    ) as Map<String, dynamic>;

    return MiCupon.fromJson(data);
  }
}