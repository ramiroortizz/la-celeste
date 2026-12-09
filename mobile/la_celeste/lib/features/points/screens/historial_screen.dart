import 'package:flutter/material.dart';

import '../../../core/network/api_client.dart';
import '../../../core/network/api_exception.dart';
import '../../../shared/models/movimiento_puntos.dart';
import '../services/puntos_service.dart';

class HistorialScreen extends StatefulWidget {
  const HistorialScreen({super.key, required this.api});

  final ApiClient api;

  @override
  State<HistorialScreen> createState() => _HistorialScreenState();
}

class _HistorialScreenState extends State<HistorialScreen> {
  late final PuntosService _service;
  final List<MovimientoPuntos> _items = [];

  int _pagina = 1;
  int _total = 0;
  bool _cargando = true;
  bool _cargandoMas = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    _service = PuntosService(widget.api);
    _cargar(1);
  }

  bool get _hayMas => _items.length < _total;

  Future<void> _cargar(int pagina) async {
    setState(() {
      if (pagina == 1) {
        _cargando = true;
        _error = null;
      } else {
        _cargandoMas = true;
      }
    });

    try {
      final h = await _service.historial(pagina: pagina, tamano: 20);
      if (!mounted) return;

      setState(() {
        if (pagina == 1) {
          _items
            ..clear()
            ..addAll(h.items);
        } else {
          _items.addAll(h.items);
        }
        _pagina = h.pagina;
        _total = h.total;
        _error = null;
      });
    } on ApiException catch (e) {
      if (!mounted) return;
      setState(() => _error = e.mensaje);
    } catch (e) {
      if (!mounted) return;
      setState(() => _error = 'Error inesperado: $e');
    } finally {
      if (mounted) {
        setState(() {
          _cargando = false;
          _cargandoMas = false;
        });
      }
    }
  }

  String _fecha(DateTime utc) {
    final l = utc.toLocal();
    String d(int n) => n.toString().padLeft(2, '0');
    return '${d(l.day)}/${d(l.month)}/${l.year} ${d(l.hour)}:${d(l.minute)}';
  }

  @override
  Widget build(BuildContext context) {
    final Widget body;
    if (_cargando) {
      body = const Center(child: CircularProgressIndicator());
    } else if (_error != null && _items.isEmpty) {
      body = Center(
        child: Padding(
          padding: const EdgeInsets.all(24),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              const Icon(Icons.cloud_off, size: 56),
              const SizedBox(height: 16),
              Text(_error!, textAlign: TextAlign.center),
              const SizedBox(height: 24),
              FilledButton(
                onPressed: () => _cargar(1),
                child: const Text('Reintentar'),
              ),
            ],
          ),
        ),
      );
    } else if (_items.isEmpty) {
      body = const Center(child: Text('No hay movimientos todavía.'));
    } else {
      body = RefreshIndicator(
        onRefresh: () => _cargar(1),
        child: ListView.separated(
          padding: const EdgeInsets.all(16),
          itemCount: _items.length + (_hayMas ? 1 : 0),
          separatorBuilder: (_, __) => const SizedBox(height: 8),
          itemBuilder: (context, index) {
            if (index >= _items.length) return _botonMas();
            return _tarjeta(_items[index]);
          },
        ),
      );
    }

    return Scaffold(
      appBar: AppBar(title: const Text('Historial de puntos')),
      body: body,
    );
  }

  Widget _botonMas() => Padding(
        padding: const EdgeInsets.symmetric(vertical: 8),
        child: SizedBox(
          width: double.infinity,
          child: OutlinedButton(
            onPressed: _cargandoMas ? null : () => _cargar(_pagina + 1),
            child: _cargandoMas
                ? const SizedBox(
                    height: 20,
                    width: 20,
                    child: CircularProgressIndicator(strokeWidth: 2),
                  )
                : Text('Cargar más (${_items.length} de $_total)'),
          ),
        ),
      );

  Widget _tarjeta(MovimientoPuntos m) {
    final credito = m.esCredito;
    final color = credito ? Colors.green : Colors.red;

    return Card(
      child: ListTile(
        leading: CircleAvatar(
          backgroundColor: color.withValues(alpha: 0.15),
          child: Icon(credito ? Icons.add : Icons.remove, color: color),
        ),
        title: Text(
          m.descripcion.isEmpty
              ? (credito ? 'Crédito de puntos' : 'Débito de puntos')
              : m.descripcion,
        ),
        subtitle: Text(_fecha(m.fechaCreacionUtc)),
        trailing: Text(
          '${credito ? '+' : '-'}${m.cantidad}',
          style: TextStyle(
            color: color,
            fontWeight: FontWeight.bold,
            fontSize: 16,
          ),
        ),
      ),
    );
  }
}