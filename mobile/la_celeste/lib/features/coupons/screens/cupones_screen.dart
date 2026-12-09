import 'package:flutter/material.dart';

import '../../../core/network/api_client.dart';
import '../../../core/network/api_exception.dart';
import '../../../shared/models/mi_cupon.dart';
import '../services/cupones_service.dart';

class CuponesScreen extends StatefulWidget {
  const CuponesScreen({super.key, required this.api});

  final ApiClient api;

  @override
  State<CuponesScreen> createState() => _CuponesScreenState();
}

class _CuponesScreenState extends State<CuponesScreen> {
  late final CuponesService _service;
  late Future<List<MiCupon>> _futuro;
  final Set<String> _usando = {};

  @override
  void initState() {
    super.initState();
    _service = CuponesService(widget.api);
    _futuro = _service.mios();
  }

  Future<void> _recargar() async {
    setState(() {
      _futuro = _service.mios();
    });
    await _futuro;
  }

  Future<void> _usar(MiCupon cupon) async {
    final confirmar = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('Usar cupón'),
        content: Text(
          '¿Marcar "${cupon.nombre}" como usado? Esta acción no se puede deshacer.',
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context, false),
            child: const Text('Cancelar'),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(context, true),
            child: const Text('Usar'),
          ),
        ],
      ),
    );

    if (confirmar != true) return;

    setState(() => _usando.add(cupon.id));

    try {
      await _service.usar(cupon.id);
      if (!mounted) return;
      ScaffoldMessenger.of(context)
        ..hideCurrentSnackBar()
        ..showSnackBar(const SnackBar(content: Text('Cupón usado.')));
      await _recargar();
    } on ApiException catch (e) {
      if (!mounted) return;
      _error(_mensajeUso(e));
    } catch (e) {
      if (!mounted) return;
      _error('Error inesperado: $e');
    } finally {
      if (mounted) {
        setState(() => _usando.remove(cupon.id));
      }
    }
  }

  void _error(String mensaje) {
    ScaffoldMessenger.of(context)
      ..hideCurrentSnackBar()
      ..showSnackBar(
        SnackBar(
          content: Text(mensaje),
          backgroundColor: Theme.of(context).colorScheme.error,
        ),
      );
  }

  String _mensajeUso(ApiException e) {
    if (e.statusCode == 409) {
      final m = e.mensaje.toLowerCase();
      if (m.contains('vencido')) return 'Ese cupón ya venció.';
      if (m.contains('disponible')) return 'Ese cupón ya no está disponible.';
      return 'No se pudo usar el cupón. Intentá de nuevo.';
    }
    if (e.statusCode == 404) return 'Ese cupón ya no existe.';
    return e.mensaje;
  }

  String _fecha(DateTime utc) {
    final l = utc.toLocal();
    String d(int n) => n.toString().padLeft(2, '0');
    return '${d(l.day)}/${d(l.month)}/${l.year}';
  }

  Color _colorEstado(String estado) {
    switch (estado) {
      case 'Disponible':
        return Colors.green;
      case 'Usado':
        return Colors.grey;
      default:
        return Colors.orange;
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Mis cupones')),
      body: FutureBuilder<List<MiCupon>>(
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

          final cupones = snapshot.data ?? const <MiCupon>[];

          if (cupones.isEmpty) {
            return const Center(
              child: Text('No tenés cupones asignados.'),
            );
          }

          return RefreshIndicator(
            onRefresh: _recargar,
            child: ListView.separated(
              padding: const EdgeInsets.all(16),
              itemCount: cupones.length,
              separatorBuilder: (_, __) => const SizedBox(height: 12),
              itemBuilder: (context, index) => _tarjeta(cupones[index]),
            ),
          );
        },
      ),
    );
  }

  Widget _tarjeta(MiCupon c) {
    final usando = _usando.contains(c.id);
    final color = _colorEstado(c.estado);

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
                    c.nombre,
                    style: Theme.of(context).textTheme.titleMedium,
                  ),
                ),
                Container(
                  padding:
                      const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                  decoration: BoxDecoration(
                    color: color.withValues(alpha: 0.15),
                    borderRadius: BorderRadius.circular(12),
                  ),
                  child: Text(
                    c.estado,
                    style: TextStyle(
                      color: color,
                      fontWeight: FontWeight.w600,
                      fontSize: 12,
                    ),
                  ),
                ),
              ],
            ),
            if (c.descripcion.isNotEmpty) ...[
              const SizedBox(height: 4),
              Text(
                c.descripcion,
                style: Theme.of(context).textTheme.bodyMedium,
              ),
            ],
            const SizedBox(height: 6),
            Text(
              'Código: ${c.codigo}',
              style: Theme.of(context).textTheme.bodySmall,
            ),
            Text(
              'Vence: ${_fecha(c.fechaVencimientoUtc)}',
              style: Theme.of(context).textTheme.bodySmall,
            ),
            if (c.disponible) ...[
              const SizedBox(height: 12),
              SizedBox(
                width: double.infinity,
                child: FilledButton(
                  onPressed: usando ? null : () => _usar(c),
                  child: usando
                      ? const SizedBox(
                          height: 20,
                          width: 20,
                          child: CircularProgressIndicator(strokeWidth: 2),
                        )
                      : const Text('Usar cupón'),
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }
}