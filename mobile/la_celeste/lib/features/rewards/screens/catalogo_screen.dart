import 'package:flutter/material.dart';

import '../../../core/network/api_client.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/utils/idempotency.dart';
import '../../../shared/models/premio.dart';
import '../services/premios_service.dart';

class CatalogoScreen extends StatefulWidget {
  const CatalogoScreen({super.key, required this.api});

  final ApiClient api;

  @override
  State<CatalogoScreen> createState() => _CatalogoScreenState();
}

class _CatalogoScreenState extends State<CatalogoScreen> {
  late final PremiosService _service;
  late Future<List<Premio>> _futuro;

  final Map<String, String> _clavesEnCurso = {};
  final Set<String> _enviando = {};

  @override
  void initState() {
    super.initState();
    _service = PremiosService(widget.api);
    _futuro = _service.listar();
  }

  Future<void> _recargar() async {
    setState(() {
      _futuro = _service.listar();
    });
    await _futuro;
  }

  Future<void> _canjear(Premio premio) async {
    final confirmar = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('Canjear premio'),
        content: Text(
          '¿Canjear "${premio.nombre}" por ${premio.costoPuntos} puntos?',
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context, false),
            child: const Text('Cancelar'),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(context, true),
            child: const Text('Canjear'),
          ),
        ],
      ),
    );

    if (confirmar != true) return;

    // Clave estable por premio: si el usuario reintenta, se reusa la misma
    // para que el backend no aplique el canje dos veces.
    final clave = _clavesEnCurso.putIfAbsent(premio.id, generarIdempotencyKey);

    setState(() => _enviando.add(premio.id));

    try {
      final resultado = await _service.canjear(
        premioId: premio.id,
        idempotencyKey: clave,
      );

      _clavesEnCurso.remove(premio.id);

      if (!mounted) return;

      await showDialog<void>(
        context: context,
        builder: (context) => AlertDialog(
          title: Text(resultado.repetido ? 'Canje ya registrado' : '¡Canjeado!'),
          content: Text(
            '${resultado.premio}\nTe quedan ${resultado.saldoPuntos} puntos.',
          ),
          actions: [
            FilledButton(
              onPressed: () => Navigator.pop(context),
              child: const Text('Genial'),
            ),
          ],
        ),
      );

      await _recargar();
    } on ApiException catch (e) {
      if (!mounted) return;
      _mostrarError(_mensajeCanje(e));
    } catch (e) {
      if (!mounted) return;
      _mostrarError('Error inesperado: $e');
    } finally {
      if (mounted) {
        setState(() => _enviando.remove(premio.id));
      }
    }
  }

  void _mostrarError(String mensaje) {
    ScaffoldMessenger.of(context)
      ..hideCurrentSnackBar()
      ..showSnackBar(
        SnackBar(
          content: Text(mensaje),
          backgroundColor: Theme.of(context).colorScheme.error,
        ),
      );
  }

  String _mensajeCanje(ApiException e) {
    if (e.statusCode == 409) {
      final m = e.mensaje.toLowerCase();
      if (m.contains('stock')) return 'No hay stock de ese premio.';
      if (m.contains('saldo')) return 'No te alcanzan los puntos para ese premio.';
      if (m.contains('inactivo')) return 'Ese premio ya no está disponible.';
      return 'No se pudo completar el canje. Intentá de nuevo.';
    }
    if (e.statusCode == 404) return 'Ese premio ya no existe.';
    return e.mensaje;
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Premios')),
      body: FutureBuilder<List<Premio>>(
        future: _futuro,
        builder: (context, snapshot) {
          if (snapshot.connectionState == ConnectionState.waiting) {
            return const Center(child: CircularProgressIndicator());
          }

          if (snapshot.hasError) {
            return Center(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    const Icon(Icons.cloud_off, size: 56),
                    const SizedBox(height: 16),
                    Text('${snapshot.error}', textAlign: TextAlign.center),
                    const SizedBox(height: 24),
                    FilledButton(
                      onPressed: _recargar,
                      child: const Text('Reintentar'),
                    ),
                  ],
                ),
              ),
            );
          }

          final premios = snapshot.data ?? const <Premio>[];

          if (premios.isEmpty) {
            return const Center(
              child: Text('No hay premios disponibles por ahora.'),
            );
          }

          return RefreshIndicator(
            onRefresh: _recargar,
            child: ListView.separated(
              padding: const EdgeInsets.all(16),
              itemCount: premios.length,
              separatorBuilder: (_, __) => const SizedBox(height: 12),
              itemBuilder: (context, index) {
                final premio = premios[index];
                final enviando = _enviando.contains(premio.id);

                return Card(
                  child: Padding(
                    padding: const EdgeInsets.all(16),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Row(
                          children: [
                            Expanded(
                              child: Text(
                                premio.nombre,
                                style: Theme.of(context).textTheme.titleMedium,
                              ),
                            ),
                            Text(
                              '${premio.costoPuntos} pts',
                              style: Theme.of(context)
                                  .textTheme
                                  .titleMedium
                                  ?.copyWith(
                                    fontWeight: FontWeight.bold,
                                    color: Theme.of(context).colorScheme.primary,
                                  ),
                            ),
                          ],
                        ),
                        if (premio.descripcion.isNotEmpty) ...[
                          const SizedBox(height: 4),
                          Text(
                            premio.descripcion,
                            style: Theme.of(context).textTheme.bodyMedium,
                          ),
                        ],
                        const SizedBox(height: 6),
                        Text(
                          premio.stock > 0 ? 'Stock: ${premio.stock}' : 'Sin stock',
                          style: Theme.of(context).textTheme.bodySmall,
                        ),
                        const SizedBox(height: 12),
                        SizedBox(
                          width: double.infinity,
                          child: FilledButton(
                            onPressed: (premio.disponible && !enviando)
                                ? () => _canjear(premio)
                                : null,
                            child: enviando
                                ? const SizedBox(
                                    height: 20,
                                    width: 20,
                                    child: CircularProgressIndicator(
                                      strokeWidth: 2,
                                    ),
                                  )
                                : Text(
                                    premio.disponible ? 'Canjear' : 'No disponible',
                                  ),
                          ),
                        ),
                      ],
                    ),
                  ),
                );
              },
            ),
          );
        },
      ),
    );
  }
}