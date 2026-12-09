class MiCupon {
  MiCupon({
    required this.id,
    required this.nombre,
    required this.descripcion,
    required this.codigo,
    required this.estado,
    required this.fechaAsignacionUtc,
    required this.fechaVencimientoUtc,
    required this.fechaUsoUtc,
  });

  final String id; // id de la asignación (para PATCH .../usar)
  final String nombre;
  final String descripcion;
  final String codigo;
  final String estado; // "Disponible" | "Usado" | "Vencido"
  final DateTime fechaAsignacionUtc;
  final DateTime fechaVencimientoUtc;
  final DateTime? fechaUsoUtc;

  bool get disponible => estado == 'Disponible';

  factory MiCupon.fromJson(Map<String, dynamic> json) => MiCupon(
        id: json['id'] as String,
        nombre: json['nombre'] as String,
        descripcion: json['descripcion'] as String,
        codigo: json['codigo'] as String,
        estado: json['estado'] as String,
        fechaAsignacionUtc:
            DateTime.parse(json['fechaAsignacionUtc'] as String),
        fechaVencimientoUtc:
            DateTime.parse(json['fechaVencimientoUtc'] as String),
        fechaUsoUtc: json['fechaUsoUtc'] == null
            ? null
            : DateTime.parse(json['fechaUsoUtc'] as String),
      );
}