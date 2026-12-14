import 'package:flutter/material.dart';
import 'package:flutter/animation.dart';

import '../../../core/network/api_client.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_widgets.dart'
    show
        AppLoading,
        AppEmptyState,
        AppErrorState,
        AppCard,
        AppActionButton,
        AppGap,
        AppDivider,
        AppListItemAnimation,
        AppStatusChip,
        AppEstadoChip;
import '../../../shared/models/movimiento_puntos.dart';
import '../services/puntos_service.dart';

class HistorialScreen extends StatefulWidget {
  const HistorialScreen({super.key, required this.api});

  final ApiClient api;

  @override
  State<HistorialScreen> createState() => _HistorialScreenState();
}

class _HistorialScreenState extends State<HistorialScreen>
    with SingleTickerProviderStateMixin {
  late final PuntosService _service;
  final List<MovimientoPuntos> _items = [];

  int _pagina = 1;
  int _total = 0;
  bool _cargando = true;
  bool _cargandoMas = false;
  String? _error;

  late final AnimationController _animController;
  late final Animation<double> _listaOpacity;
  late final Animation<Offset> _listaDesplazamiento;

  @override
  void initState() {
    super.initState();
    _service = PuntosService(widget.api);

    _animController = AnimationController(
      duration: const Duration(milliseconds: 600),
      vsync: this,
    );
    _listaOpacity = Tween<double>(begin: 0.0, end: 1.0).animate(
      CurvedAnimation(parent: _animController, curve: Curves.easeOutCubic),
    );
    _listaDesplazamiento = Tween<Offset>(
      begin: const Offset(0, 0.1),
      end: Offset.zero,
    ).animate(
      CurvedAnimation(parent: _animController, curve: Curves.easeOutCubic),
    );

    _cargar(1);
  }

  @override
  void dispose() {
    _animController.dispose();
    super.dispose();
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
        _animController.forward();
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

  String _fechaCorta(DateTime utc) {
    final l = utc.toLocal();
    String d(int n) => n.toString().padLeft(2, '0');
    return '${d(l.day)}/${d(l.month)}/${l.year}';
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);

    return Scaffold(
      backgroundColor: theme.scaffoldBackgroundColor,
      appBar: AppBar(
        title: const Text('Historial de puntos'),
        centerTitle: true,
        actions: [
          if (!_cargando && _items.isNotEmpty)
            IconButton(
              tooltip: 'Actualizar',
              onPressed: () => _cargar(1),
              icon: const Icon(Icons.refresh_rounded),
            ),
        ],
      ),
      body: _buildCuerpo(theme),
    );
  }

  Widget _buildCuerpo(ThemeData theme) {
    if (_cargando) {
      return _buildSkeleton(theme);
    }

    if (_error != null && _items.isEmpty) {
      return AppErrorState(
        mensaje: _error!,
        reintentar: () => _cargar(1),
        icono: Icons.cloud_off_rounded,
      );
    }

    if (_items.isEmpty) {
      return AppEmptyState(
        icon: Icons.receipt_long_rounded,
        titulo: 'No hay movimientos todavía',
        subtitulo: 'Tus acreditaciones y canjes\naparecerán acá.',
        accion: () => _cargar(1),
        textoAccion: 'Actualizar',
      );
    }

    return AnimatedBuilder(
      animation: _animController,
      builder: (context, child) => Opacity(
        opacity: _listaOpacity.value,
        child: Transform.translate(
          offset: _listaDesplazamiento.value * 20,
          child: child,
        ),
      ),
      child: RefreshIndicator(
        onRefresh: () => _cargar(1),
        child: ListView.separated(
          padding: const EdgeInsets.all(16),
          itemCount: _items.length + (_hayMas ? 1 : 0),
          separatorBuilder: (_, __) => const SizedBox(height: 8),
          itemBuilder: (context, index) {
            if (index >= _items.length) return _botonMas();
            return AppListItemAnimation(
              index: index,
              child: _TarjetaMovimiento(
                movimiento: _items[index],
                fechaCompleta: _fecha(_items[index].fechaCreacionUtc),
              ),
            );
          },
        ),
      ),
    );
  }

  Widget _buildSkeleton(ThemeData theme) {
    return ListView(
      padding: const EdgeInsets.all(16),
      children: List.generate(5, (i) => Padding(
        padding: const EdgeInsets.only(bottom: 8),
        child: _SkeletonMovimiento(theme),
      )),
    );
  }

  Widget _botonMas() => Padding(
        padding: const EdgeInsets.symmetric(vertical: 8),
        child: AppActionButton(
          onPressed: _cargandoMas ? null : () => _cargar(_pagina + 1),
          cargando: _cargandoMas,
          anchoCompleto: true,
          alto: 48,
          colorFondo: Theme.of(context).colorScheme.surfaceContainerHighest,
          colorTexto: Theme.of(context).colorScheme.onSurfaceVariant,
          child: _cargandoMas
              ? const SizedBox(
                  height: 20,
                  width: 20,
                  child: CircularProgressIndicator(strokeWidth: 2),
                )
              : Text('Cargar más (${_items.length} de $_total)'),
        ),
      );
}

/// Tarjeta de movimiento mejorada
class _TarjetaMovimiento extends StatelessWidget {
  const _TarjetaMovimiento({
    required this.movimiento,
    required this.fechaCompleta,
  });

  final MovimientoPuntos movimiento;
  final String fechaCompleta;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final credito = movimiento.esCredito;
    final color = credito
        ? theme.colorScheme.tertiary
        : theme.colorScheme.error;
    final icono = credito ? Icons.add_rounded : Icons.remove_rounded;
    final tipoTexto = credito ? 'Crédito' : 'Débito';

    return AppCard(
      margin: EdgeInsets.zero,
      padding: const EdgeInsets.all(16),
      animarEntrada: false,
      elevacion: 1,
      child: Row(
        children: [
          // Avatar tipo movimiento
          Container(
            width: 48,
            height: 48,
            decoration: BoxDecoration(
              color: color.withValues(alpha: 0.15),
              borderRadius: BorderRadius.circular(12),
            ),
            child: Icon(
              icono,
              size: 24,
              color: color,
            ),
          ),
          const SizedBox(width: 16),

          // Info principal
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Row(
                  children: [
                    Text(
                      movimiento.descripcion.isEmpty
                          ? '$tipoTexto de puntos'
                          : movimiento.descripcion,
                      style: theme.textTheme.titleMedium?.copyWith(
                        fontWeight: FontWeight.w600,
                        color: theme.colorScheme.onSurface,
                      ),
                    ),
                    const SizedBox(width: 8),
                    AppStatusChip(
                      texto: tipoTexto,
                      estado: credito ? AppEstadoChip.exito : AppEstadoChip.error,
                      icono: credito ? Icons.arrow_upward_rounded : Icons.arrow_downward_rounded,
                      tamano: 11,
                    ),
                  ],
                ),
                const SizedBox(height: 4),
                Text(
                  fechaCompleta,
                  style: theme.textTheme.bodySmall?.copyWith(
                    color: theme.colorScheme.onSurfaceVariant,
                  ),
                ),
                if (movimiento.referenciaOperacion != null &&
                    movimiento.referenciaOperacion!.isNotEmpty) ...[
                  const SizedBox(height: 2),
                  Text(
                    'Ref: ${movimiento.referenciaOperacion}',
                    style: theme.textTheme.labelSmall?.copyWith(
                      color: theme.colorScheme.onSurfaceVariant.withValues(alpha: 0.6),
                      fontFamily: 'monospace',
                    ),
                    overflow: TextOverflow.ellipsis,
                  ),
                ],
              ],
            ),
          ),

          // Cantidad destacada
          Column(
            crossAxisAlignment: CrossAxisAlignment.end,
            children: [
              Text(
                '${credito ? '+' : '-'}${movimiento.cantidad}',
                style: theme.textTheme.titleLarge?.copyWith(
                  fontWeight: FontWeight.w800,
                  color: color,
                  letterSpacing: -0.5,
                ),
              ),
              const SizedBox(height: 2),
              Text(
                'pts',
                style: theme.textTheme.labelSmall?.copyWith(
                  color: color,
                  fontWeight: FontWeight.w600,
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }
}

/// Skeleton para movimiento
class _SkeletonMovimiento extends StatelessWidget {
  const _SkeletonMovimiento(this.theme);

  final ThemeData theme;

  @override
  Widget build(BuildContext context) {
    return AppCard(
      margin: EdgeInsets.zero,
      padding: const EdgeInsets.all(16),
      animarEntrada: false,
      child: Row(
        children: [
          Container(
            width: 48,
            height: 48,
            decoration: BoxDecoration(
              color: theme.colorScheme.surfaceContainerHighest,
              borderRadius: BorderRadius.circular(12),
            ),
          ),
          const SizedBox(width: 16),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Container(
                  height: 20,
                  width: 160,
                  decoration: BoxDecoration(
                    color: theme.colorScheme.surfaceContainerHighest,
                    borderRadius: BorderRadius.circular(8),
                  ),
                ),
                const SizedBox(height: 6),
                Container(
                  height: 14,
                  width: 120,
                  decoration: BoxDecoration(
                    color: theme.colorScheme.surfaceContainerHighest,
                    borderRadius: BorderRadius.circular(8),
                  ),
                ),
                const SizedBox(height: 4),
                Container(
                  height: 12,
                  width: 100,
                  decoration: BoxDecoration(
                    color: theme.colorScheme.surfaceContainerHighest,
                    borderRadius: BorderRadius.circular(8),
                  ),
                ),
              ],
            ),
          ),
          Column(
            crossAxisAlignment: CrossAxisAlignment.end,
            children: [
              Container(
                height: 28,
                width: 60,
                decoration: BoxDecoration(
                  color: theme.colorScheme.surfaceContainerHighest,
                  borderRadius: BorderRadius.circular(8),
                ),
              ),
              const SizedBox(height: 2),
              Container(
                height: 12,
                width: 30,
                decoration: BoxDecoration(
                  color: theme.colorScheme.surfaceContainerHighest,
                  borderRadius: BorderRadius.circular(8),
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }
}