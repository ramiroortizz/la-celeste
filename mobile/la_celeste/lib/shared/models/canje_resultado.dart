class CanjeResultado {
  CanjeResultado({
    required this.id,
    required this.premioId,
    required this.premio,
    required this.puntosUtilizados,
    required this.saldoPuntos,
    required this.estado,
    required this.fechaCanjeUtc,
    required this.repetido,
  });

  final String id;
  final String premioId;
  final String premio;
  final int puntosUtilizados;
  final int saldoPuntos;
  final String estado;
  final DateTime fechaCanjeUtc;
  final bool repetido;

  factory CanjeResultado.fromJson(Map<String, dynamic> json) => CanjeResultado(
        id: json['id'] as String,
        premioId: json['premioId'] as String,
        premio: json['premio'] as String,
        puntosUtilizados: json['puntosUtilizados'] as int,
        saldoPuntos: json['saldoPuntos'] as int,
        estado: json['estado'] as String,
        fechaCanjeUtc: DateTime.parse(json['fechaCanjeUtc'] as String),
        repetido: json['repetido'] as bool,
      );
}