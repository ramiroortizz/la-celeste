import 'package:flutter/material.dart';
import 'package:flutter/animation.dart';

import '../../../core/network/api_client.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/widgets/app_widgets.dart';
import '../../../shared/models/mi_cupon.dart';
import '../services/cupones_service.dart';

class CuponesScreen extends StatefulWidget {
  const CuponesScreen({super.key, required this.api});

  final ApiClient api;

  @override
  State<CuponesScreen> createState() => _CuponesScreenState();
}

class _CuponesScreenState extends State<CuponesScreen>
    with SingleTickerProviderStateMixin {
  late final CuponesService _service;
  late Future<List<MiCupon>> _futuro;

  final Set<String> _usando = {};

  late final AnimationController _animController;
  late final Animation<double> _listaOpacity;
  late final Animation<Offset> _listaDesplazamiento;

  @override
  void initState() {
    super.initState();
    _service = CuponesService(widget.api);
    _futuro = _service.mios();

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
    _animController.forward();
  }

  @override
  void dispose() {
    _animController.dispose();
    super.dispose();
  }

  Future<void> _recargar() async {
    setState(() {
      _futuro = _service.mios();
      _animController.reset();
      _animController.forward();
    });
    await _futuro;
  }

  Future<void> _usar(MiCupon cupon) async {
    final confirmar = await showDialog<bool>(
      context: context,
      builder: (context) => _DialogoConfirmacion(
        titulo: 'Usar cupón',
        contenido: '¿Marcar "${cupon.nombre}" como usado?\nEsta acción no se puede deshacer.',
        textoConfirmar: 'Usar',
        colorConfirmar: Theme.of(context).colorScheme.tertiary,
        icono: Icons.check_circle_outline_rounded,
      ),
    );

    if (confirmar != true) return;

    setState(() => _usando.add(cupon.id));

    try {
      await _service.usar(cupon.id);
      if (!mounted) return;

      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(
          content: const Row(
            children: [
              Icon(Icons.check_circle_rounded, color: Colors.white, size: 20),
              SizedBox(width: 12),
              Text('Cupón marcado como usado'),
            ],
          ),
          backgroundColor: Theme.of(context).colorScheme.tertiary,
          behavior: SnackBarBehavior.floating,
          shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
          margin: const EdgeInsets.all(16),
        ),
      );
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
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(
        content: Text(mensaje),
        backgroundColor: Theme.of(context).colorScheme.error,
        behavior: SnackBarBehavior.floating,
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
        margin: const EdgeInsets.all(16),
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

  AppEstadoChip _estadoChip(String estado) {
    return switch (estado) {
      'Disponible' => AppEstadoChip.exito,
      'Usado' => AppEstadoChip.neutro,
      'Vencido' => AppEstadoChip.error,
      _ => AppEstadoChip.advertencia,
    };
  }

  IconData _iconoEstado(String estado) {
    return switch (estado) {
      'Disponible' => Icons.check_circle_rounded,
      'Usado' => Icons.done_all_rounded,
      'Vencido' => Icons.schedule_rounded,
      _ => Icons.help_outline_rounded,
    };
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);

    return Scaffold(
      backgroundColor: theme.scaffoldBackgroundColor,
      appBar: AppBar(
        title: const Text('Mis cupones'),
        centerTitle: true,
      ),
      body: FutureBuilder<List<MiCupon>>(
        future: _futuro,
        builder: (context, snapshot) {
          if (snapshot.connectionState == ConnectionState.waiting) {
            return _buildSkeleton(theme);
          }

          if (snapshot.hasError) {
            return _buildError(theme);
          }

          final cupones = snapshot.data ?? const <MiCupon>[];

          if (cupones.isEmpty) {
            return _buildVacio(theme);
          }

          // Separar disponibles de usados/vencidos
          final disponibles = cupones.where((c) => c.disponible).toList();
          final otros = cupones.where((c) => !c.disponible).toList();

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
              onRefresh: _recargar,
              child: ListView(
                padding: const EdgeInsets.all(16),
                children: [
                  if (disponibles.isNotEmpty) ...[
                    _SeccionTitulo(
                      titulo: 'Disponibles',
                      cantidad: disponibles.length,
                      color: theme.colorScheme.tertiary,
                      icono: Icons.confirmation_number_rounded,
                    ),
                    const SizedBox(height: 12),
                    ...disponibles.asMap().entries.map((entry) =>
                      AppListItemAnimation(
                        index: entry.key,
                        child: _TarjetaCupon(
                          cupon: entry.value,
                          usando: _usando.contains(entry.value.id),
                          onUsar: () => _usar(entry.value),
                        ),
                      ),
                    ),
                    const SizedBox(height: 24),
                  ],
                  if (otros.isNotEmpty) ...[
                    _SeccionTitulo(
                      titulo: 'Historial',
                      cantidad: otros.length,
                      color: theme.colorScheme.onSurfaceVariant,
                      icono: Icons.history_rounded,
                    ),
                    const SizedBox(height: 12),
                    ...otros.asMap().entries.map((entry) =>
                      AppListItemAnimation(
                        index: entry.key,
                        child: _TarjetaCupon(
                          cupon: entry.value,
                          usando: false,
                          onUsar: () {},
                        ),
                      ),
                    ),
                  ],
                ],
              ),
            ),
          );
        },
      ),
    );
  }

  Widget _buildSkeleton(ThemeData theme) {
    return ListView(
      padding: const EdgeInsets.all(16),
      children: List.generate(3, (i) => Padding(
        padding: const EdgeInsets.only(bottom: 12),
        child: _SkeletonCupon(theme),
      )),
    );
  }

  Widget _buildError(ThemeData theme) {
    return AppErrorState(
      mensaje: 'No se pudieron cargar tus cupones',
      reintentar: _recargar,
      icono: Icons.cloud_off_rounded,
    );
  }

  Widget _buildVacio(ThemeData theme) {
    return AppEmptyState(
      icon: Icons.confirmation_number_rounded,
      titulo: 'No tenés cupones asignados',
      subtitulo: 'Cuando el staff te asigne uno,\naparecerá acá.',
      accion: _recargar,
      textoAccion: 'Actualizar',
    );
  }
}

/// Título de sección
class _SeccionTitulo extends StatelessWidget {
  const _SeccionTitulo({
    required this.titulo,
    required this.cantidad,
    required this.color,
    required this.icono,
  });

  final String titulo;
  final int cantidad;
  final Color color;
  final IconData icono;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);

    return Row(
      children: [
        Container(
          width: 36,
          height: 36,
          decoration: BoxDecoration(
            color: color.withValues(alpha: 0.15),
            borderRadius: BorderRadius.circular(10),
          ),
          child: Icon(icono, size: 20, color: color),
        ),
        const SizedBox(width: 12),
        Text(
          titulo,
          style: theme.textTheme.titleMedium?.copyWith(
            fontWeight: FontWeight.w700,
            color: theme.colorScheme.onSurface,
          ),
        ),
        const SizedBox(width: 8),
        Container(
          padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
          decoration: BoxDecoration(
            color: color.withValues(alpha: 0.15),
            borderRadius: BorderRadius.circular(8),
          ),
          child: Text(
            '$cantidad',
            style: theme.textTheme.labelMedium?.copyWith(
              fontWeight: FontWeight.w700,
              color: color,
            ),
          ),
        ),
      ],
    );
  }
}

/// Tarjeta de cupón mejorada
class _TarjetaCupon extends StatelessWidget {
  const _TarjetaCupon({
    required this.cupon,
    required this.usando,
    required this.onUsar,
  });

  final MiCupon cupon;
  final bool usando;
  final VoidCallback onUsar;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final disponible = cupon.disponible;
    final estadoChip = _estadoChip(cupon.estado);
    final iconoEstado = _iconoEstado(cupon.estado);
    final colorEstado = _colorEstado(cupon.estado, theme);

    return AppCard(
      margin: EdgeInsets.zero,
      padding: const EdgeInsets.all(16),
      onTap: disponible ? onUsar : null,
      elevacion: 1,
      animarEntrada: false,
      borderColor: disponible
          ? theme.colorScheme.tertiary.withValues(alpha: 0.3)
          : theme.dividerColor,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          // Header: nombre + badge estado
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Container(
                width: 48,
                height: 48,
                decoration: BoxDecoration(
                  color: colorEstado.withValues(alpha: 0.15),
                  borderRadius: BorderRadius.circular(12),
                ),
                child: Icon(
                  Icons.confirmation_number_rounded,
                  size: 24,
                  color: colorEstado,
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      cupon.nombre,
                      style: theme.textTheme.titleMedium?.copyWith(
                        fontWeight: FontWeight.w700,
                        color: theme.colorScheme.onSurface,
                      ),
                    ),
                    if (cupon.descripcion.isNotEmpty) ...[
                      const SizedBox(height: 2),
                      Text(
                        cupon.descripcion,
                        style: theme.textTheme.bodyMedium?.copyWith(
                          color: theme.colorScheme.onSurfaceVariant,
                        ),
                        maxLines: 1,
                        overflow: TextOverflow.ellipsis,
                      ),
                    ],
                  ],
                ),
              ),
              AppStatusChip(
                texto: cupon.estado,
                estado: estadoChip,
                icono: iconoEstado,
              ),
            ],
          ),
          const SizedBox(height: 12),

          // Detalles
          AppDivider(indent: 60, endIndent: 16),
          const SizedBox(height: 8),

          Row(
            children: [
              Expanded(
                child: _InfoColumna(
                  icono: Icons.qr_code_rounded,
                  label: 'Código',
                  valor: cupon.codigo,
                  theme: theme,
                ),
              ),
              const SizedBox(width: 16),
              Expanded(
                child: _InfoColumna(
                  icono: Icons.event_rounded,
                  label: 'Vence',
                  valor: _fecha(cupon.fechaVencimientoUtc),
                  theme: theme,
                ),
              ),
            ],
          ),

          if (cupon.fechaUsoUtc != null) ...[
            const SizedBox(height: 8),
            _InfoColumna(
              icono: Icons.check_circle_rounded,
              label: 'Usado',
              valor: _fecha(cupon.fechaUsoUtc!),
              theme: theme,
              colorIcono: theme.colorScheme.tertiary,
            ),
          ],

          // Botón usar si disponible
          if (disponible) ...[
            const SizedBox(height: 12),
            SizedBox(
              width: double.infinity,
              child: AppActionButton(
                onPressed: usando ? null : onUsar,
                cargando: usando,
                alto: 44,
                colorFondo: theme.colorScheme.tertiary,
                child: Text(usando ? 'Marcando...' : 'Usar cupón'),
              ),
            ),
          ],
        ],
      ),
    );
  }

  AppEstadoChip _estadoChip(String estado) {
    return switch (estado) {
      'Disponible' => AppEstadoChip.exito,
      'Usado' => AppEstadoChip.neutro,
      'Vencido' => AppEstadoChip.error,
      _ => AppEstadoChip.advertencia,
    };
  }

  IconData _iconoEstado(String estado) {
    return switch (estado) {
      'Disponible' => Icons.check_circle_rounded,
      'Usado' => Icons.done_all_rounded,
      'Vencido' => Icons.schedule_rounded,
      _ => Icons.help_outline_rounded,
    };
  }

  Color _colorEstado(String estado, ThemeData theme) {
    return switch (estado) {
      'Disponible' => theme.colorScheme.tertiary,
      'Usado' => theme.colorScheme.onSurfaceVariant,
      'Vencido' => theme.colorScheme.error,
      _ => theme.colorScheme.primary,
    };
  }

  String _fecha(DateTime utc) {
    final l = utc.toLocal();
    String d(int n) => n.toString().padLeft(2, '0');
    return '${d(l.day)}/${d(l.month)}/${l.year}';
  }
}

/// Columna de info (icono + label + valor)
class _InfoColumna extends StatelessWidget {
  const _InfoColumna({
    required this.icono,
    required this.label,
    required this.valor,
    required this.theme,
    this.colorIcono,
  });

  final IconData icono;
  final String label;
  final String valor;
  final ThemeData theme;
  final Color? colorIcono;

  @override
  Widget build(BuildContext context) {
    return Row(
      children: [
        Icon(
          icono,
          size: 16,
          color: colorIcono ?? theme.colorScheme.onSurfaceVariant,
        ),
        const SizedBox(width: 8),
        Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              label,
              style: theme.textTheme.labelSmall?.copyWith(
                color: theme.colorScheme.onSurfaceVariant.withValues(alpha: 0.7),
                fontWeight: FontWeight.w500,
              ),
            ),
            Text(
              valor,
              style: theme.textTheme.bodyMedium?.copyWith(
                fontWeight: FontWeight.w500,
                color: theme.colorScheme.onSurface,
              ),
            ),
          ],
        ),
      ],
    );
  }
}

/// Skeleton para cupón
class _SkeletonCupon extends StatelessWidget {
  const _SkeletonCupon(this.theme);

  final ThemeData theme;

  @override
  Widget build(BuildContext context) {
    return AppCard(
      margin: EdgeInsets.zero,
      padding: const EdgeInsets.all(16),
      animarEntrada: false,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Container(
                width: 48,
                height: 48,
                decoration: BoxDecoration(
                  color: theme.colorScheme.surfaceContainerHighest,
                  borderRadius: BorderRadius.circular(12),
                ),
              ),
              const SizedBox(width: 12),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Container(
                      height: 20,
                      width: 140,
                      decoration: BoxDecoration(
                        color: theme.colorScheme.surfaceContainerHighest,
                        borderRadius: BorderRadius.circular(8),
                      ),
                    ),
                    const SizedBox(height: 4),
                    Container(
                      height: 14,
                      width: 100,
                      decoration: BoxDecoration(
                        color: theme.colorScheme.surfaceContainerHighest,
                        borderRadius: BorderRadius.circular(8),
                      ),
                    ),
                  ],
                ),
              ),
              Container(
                width: 80,
                height: 28,
                decoration: BoxDecoration(
                  color: theme.colorScheme.surfaceContainerHighest,
                  borderRadius: BorderRadius.circular(12),
                ),
              ),
            ],
          ),
          const SizedBox(height: 16),
          Container(
            height: 20,
            decoration: BoxDecoration(
              color: theme.colorScheme.surfaceContainerHighest,
              borderRadius: BorderRadius.circular(8),
            ),
          ),
          const SizedBox(height: 8),
          Row(
            children: [
              Expanded(
                child: Container(
                  height: 36,
                  decoration: BoxDecoration(
                    color: theme.colorScheme.surfaceContainerHighest,
                    borderRadius: BorderRadius.circular(8),
                  ),
                ),
              ),
              const SizedBox(width: 16),
              Expanded(
                child: Container(
                  height: 36,
                  decoration: BoxDecoration(
                    color: theme.colorScheme.surfaceContainerHighest,
                    borderRadius: BorderRadius.circular(8),
                  ),
                ),
              ),
            ],
          ),
          const SizedBox(height: 12),
          Container(
            height: 40,
            decoration: BoxDecoration(
              color: theme.colorScheme.surfaceContainerHighest,
              borderRadius: BorderRadius.circular(12),
            ),
          ),
        ],
      ),
    );
  }
}

/// Diálogo de confirmación bonito
class _DialogoConfirmacion extends StatelessWidget {
  const _DialogoConfirmacion({
    required this.titulo,
    required this.contenido,
    required this.textoConfirmar,
    required this.colorConfirmar,
    required this.icono,
  });

  final String titulo;
  final String contenido;
  final String textoConfirmar;
  final Color colorConfirmar;
  final IconData icono;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);

    return AlertDialog(
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(20)),
      titlePadding: const EdgeInsets.fromLTRB(24, 24, 24, 0),
      contentPadding: const EdgeInsets.fromLTRB(24, 16, 24, 0),
      actionsPadding: const EdgeInsets.fromLTRB(16, 0, 16, 16),
      title: Row(
        children: [
          Container(
            width: 44,
            height: 44,
            decoration: BoxDecoration(
              color: colorConfirmar.withValues(alpha: 0.15),
              borderRadius: BorderRadius.circular(12),
            ),
            child: Icon(icono, color: colorConfirmar, size: 24),
          ),
          const SizedBox(width: 12),
          Expanded(
            child: Text(
              titulo,
              style: theme.textTheme.titleLarge?.copyWith(
                fontWeight: FontWeight.w700,
              ),
            ),
          ),
        ],
      ),
      content: Text(
        contenido,
        style: theme.textTheme.bodyLarge?.copyWith(
          color: theme.colorScheme.onSurfaceVariant,
        ),
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.pop(context, false),
          child: const Text('Cancelar'),
        ),
        FilledButton(
          onPressed: () => Navigator.pop(context, true),
          style: FilledButton.styleFrom(
            backgroundColor: colorConfirmar,
            padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 12),
          ),
          child: Text(textoConfirmar),
        ),
      ],
    );
  }
}