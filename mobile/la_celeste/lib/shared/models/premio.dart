class Premio {
  Premio({
    required this.id,
    required this.nombre,
    required this.descripcion,
    required this.costoPuntos,
    required this.stock,
    required this.activo,
  });

  final String id;
  final String nombre;
  final String descripcion;
  final int costoPuntos;
  final int stock;
  final bool activo;

  bool get disponible => activo && stock > 0;

  factory Premio.fromJson(Map<String, dynamic> json) => Premio(
        id: json['id'] as String,
        nombre: json['nombre'] as String,
        descripcion: json['descripcion'] as String,
        costoPuntos: json['costoPuntos'] as int,
        stock: json['stock'] as int,
        activo: json['activo'] as bool,
      );
}