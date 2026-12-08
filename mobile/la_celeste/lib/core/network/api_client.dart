import 'dart:async';
import 'dart:convert';

import 'package:http/http.dart' as http;
import 'package:shared_preferences/shared_preferences.dart';

import '../config/api_config.dart';
import 'api_exception.dart';

class ApiClient {
  ApiClient({http.Client? cliente}) : _http = cliente ?? http.Client();

  static const String _claveToken = 'la_celeste.token';
  static const Duration _timeout = Duration(seconds: 15);

  final http.Client _http;
  String? _token;

  String? get token => _token;

  bool get tieneSesion => _token != null;

  Future<void> cargarToken() async {
    final preferencias = await SharedPreferences.getInstance();
    _token = preferencias.getString(_claveToken);
  }

  Future<void> guardarToken(String? token) async {
    _token = token;
    final preferencias = await SharedPreferences.getInstance();

    if (token == null) {
      await preferencias.remove(_claveToken);
    } else {
      await preferencias.setString(_claveToken, token);
    }
  }

  Future<dynamic> get(String ruta, {Map<String, String>? query}) =>
      _enviar('GET', ruta, query: query);

  Future<dynamic> post(String ruta, {Object? body}) =>
      _enviar('POST', ruta, body: body);

  Future<dynamic> patch(String ruta, {Object? body}) =>
      _enviar('PATCH', ruta, body: body);

  Future<dynamic> _enviar(
    String metodo,
    String ruta, {
    Object? body,
    Map<String, String>? query,
  }) async {
    final uri = Uri.parse('${ApiConfig.baseUrl}$ruta')
        .replace(queryParameters: query);

    final headers = <String, String>{
      'Content-Type': 'application/json; charset=utf-8',
      'Accept': 'application/json',
    };

    if (_token != null) {
      headers['Authorization'] = 'Bearer $_token';
    }

    final cuerpo = body == null ? null : jsonEncode(body);

    late http.Response respuesta;
    try {
      switch (metodo) {
        case 'GET':
          respuesta = await _http.get(uri, headers: headers).timeout(_timeout);
        case 'POST':
          respuesta = await _http.post(uri, headers: headers, body: cuerpo).timeout(_timeout);
        case 'PATCH':
          respuesta = await _http.patch(uri, headers: headers, body: cuerpo).timeout(_timeout);
        default:
          throw ArgumentError('Método HTTP no soportado: $metodo');
      }
    } on http.ClientException {
      throw ApiException(
        0,
        'No se pudo conectar con el servidor. Verificá que la API esté corriendo en ${ApiConfig.baseUrl}.',
      );
    } on TimeoutException {
      throw ApiException(
        0,
        'El servidor tardó demasiado en responder. Reintentá.',
      );
    }

    if (respuesta.statusCode >= 200 && respuesta.statusCode < 300) {
      if (respuesta.bodyBytes.isEmpty) {
        return null;
      }

      return jsonDecode(utf8.decode(respuesta.bodyBytes));
    }

    throw _traducirError(respuesta);
  }

  ApiException _traducirError(http.Response respuesta) {
    var mensaje = 'Ocurrió un error (${respuesta.statusCode}).';
    Map<String, List<String>>? erroresPorCampo;

    try {
      final data = jsonDecode(utf8.decode(respuesta.bodyBytes));

      if (data is Map<String, dynamic>) {
        final detail = data['detail'];
        final title = data['title'];

        if (detail is String && detail.isNotEmpty) {
          mensaje = detail;
        } else if (title is String && title.isNotEmpty) {
          mensaje = title;
        }

        final errores = data['errors'];
        if (errores is Map) {
          erroresPorCampo = errores.map(
            (campo, lista) => MapEntry(
              campo.toString(),
              (lista as List).map((e) => e.toString()).toList(),
            ),
          );

          if (erroresPorCampo.isNotEmpty) {
            mensaje = erroresPorCampo.values.first.first;
          }
        }
      }
    } catch (_) {
      // Si el cuerpo no es JSON, dejamos el mensaje genérico.
    }

    return ApiException(
      respuesta.statusCode,
      mensaje,
      erroresPorCampo: erroresPorCampo,
    );
  }
}