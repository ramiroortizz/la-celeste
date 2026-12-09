import 'movimiento_puntos.dart';

class HistorialPuntos {
  HistorialPuntos({
    required this.pagina,
    required this.tamano,
    required this.total,
    required this.items,
  });

  final int pagina;
  final int tamano;
  final int total;
  final List<MovimientoPuntos> items;

  factory HistorialPuntos.fromJson(Map<String, dynamic> json) => HistorialPuntos(
        pagina: json['pagina'] as int,
        tamano: json['tamano'] as int,
        total: json['total'] as int,
        items: (json['items'] as List<dynamic>)
            .map((e) => MovimientoPuntos.fromJson(e as Map<String, dynamic>))
            .toList(),
      );
}