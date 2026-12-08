class ApiException implements Exception {
  ApiException(this.statusCode, this.mensaje, {this.erroresPorCampo});

  final int statusCode;
  final String mensaje;
  final Map<String, List<String>>? erroresPorCampo;

  bool get esNoAutorizado => statusCode == 401;

  bool get esProhibido => statusCode == 403;

  bool get esNoEncontrado => statusCode == 404;

  bool get esConflicto => statusCode == 409;

  bool get esSinConexion => statusCode == 0;

  @override
  String toString() => mensaje;
}