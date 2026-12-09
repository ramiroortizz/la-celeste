class MovimientoPuntos {
  MovimientoPuntos({
    required this.id,
    required this.tipo,
    required this.cantidad,
    required this.descripcion,
    required this.referenciaOperacion,
    required this.fechaCreacionUtc,
  });

  final String id;
  final String tipo; // "Credito" | "Debito"
  final int cantidad;
  final String descripcion;
  final String? referenciaOperacion;
  final DateTime fechaCreacionUtc;

  bool get esCredito => tipo == 'Credito';

  factory MovimientoPuntos.fromJson(Map<String, dynamic> json) =>
      MovimientoPuntos(
        id: json['id'] as String,
        tipo: json['tipo'] as String,
        cantidad: json['cantidad'] as int,
        descripcion: json['descripcion'] as String,
        referenciaOperacion: json['referenciaOperacion'] as String?,
        fechaCreacionUtc: DateTime.parse(json['fechaCreacionUtc'] as String),
      );
}