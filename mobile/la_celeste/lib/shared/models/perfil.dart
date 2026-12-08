class Perfil {
  Perfil({
    required this.id,
    required this.nombre,
    required this.apellido,
    required this.email,
    required this.saldoPuntos,
    required this.rol,
    required this.activo,
    required this.fechaRegistroUtc,
  });

  final String id;
  final String nombre;
  final String apellido;
  final String email;
  final int saldoPuntos;
  final String rol;
  final bool activo;
  final DateTime fechaRegistroUtc;

  String get nombreCompleto => '$nombre $apellido';

  bool get esStaff => rol == 'Staff';

  factory Perfil.fromJson(Map<String, dynamic> json) => Perfil(
        id: json['id'] as String,
        nombre: json['nombre'] as String,
        apellido: json['apellido'] as String,
        email: json['email'] as String,
        saldoPuntos: json['saldoPuntos'] as int,
        rol: json['rol'] as String,
        activo: json['activo'] as bool,
        fechaRegistroUtc: DateTime.parse(json['fechaRegistroUtc'] as String),
      );
}