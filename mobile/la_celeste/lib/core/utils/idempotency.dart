import 'dart:math';

/// Genera una clave de idempotencia tipo UUID v4 (sin dependencias externas).
/// Se usa para que un canje reintentado no se aplique dos veces en el backend.
String generarIdempotencyKey() {
  final random = Random.secure();
  final bytes = List<int>.generate(16, (_) => random.nextInt(256));

  // Versión 4
  bytes[6] = (bytes[6] & 0x0f) | 0x40;
  // Variante RFC 4122
  bytes[8] = (bytes[8] & 0x3f) | 0x80;

  String hex(int b) => b.toRadixString(16).padLeft(2, '0');
  final h = bytes.map(hex).join();

  return '${h.substring(0, 8)}-${h.substring(8, 12)}-'
      '${h.substring(12, 16)}-${h.substring(16, 20)}-${h.substring(20)}';
}