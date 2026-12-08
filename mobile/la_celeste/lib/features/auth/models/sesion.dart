class Sesion {
  Sesion({
    required this.accessToken,
    required this.expiraUtc,
    required this.clienteId,
    required this.nombre,
    required this.apellido,
    required this.email,
    required this.saldoPuntos,
    required this.rol,
  });

  final String accessToken;
  final DateTime expiraUtc;
  final String clienteId;
  final String nombre;
  final String apellido;
  final String email;
  final int saldoPuntos;
  final String rol;

  factory Sesion.fromJson(Map<String, dynamic> json) => Sesion(
        accessToken: json['accessToken'] as String,
        expiraUtc: DateTime.parse(json['expiraUtc'] as String),
        clienteId: json['clienteId'] as String,
        nombre: json['nombre'] as String,
        apellido: json['apellido'] as String,
        email: json['email'] as String,
        saldoPuntos: json['saldoPuntos'] as int,
        rol: json['rol'] as String,
      );
}