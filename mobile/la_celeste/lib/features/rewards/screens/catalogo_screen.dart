import 'package:flutter/material.dart';

import '../../../core/network/api_client.dart';
import '../../../core/network/api_exception.dart';
import '../../../core/theme/app_theme.dart';
import '../../../core/utils/idempotency.dart';
import '../../../core/widgets/app_widgets.dart';
import '../../../shared/models/premio.dart';
import '../services/premios_service.dart';

class CatalogoScreen extends StatefulWidget {
  const CatalogoScreen({super.key, required this.api});

  final ApiClient api;

  @override
  State<CatalogoScreen> createState() => _CatalogoScreenState();
}

class _CatalogoScreenState extends State<CatalogoScreen>
    with SingleTickerProviderStateMixin {
  late final PremiosService _service;
  late Future<List<Premio>> _futuro;

  final Map<String, String> _clavesEnCurso = {};
  final Set<String> _enviando = {};

  late final AnimationController _animController;
  late final Animation<double> _listaOpacity;
  late final Animation<Offset> _listaDesplazamiento;

  @override
  void initState() {
    super.initState();
    _service = PremiosService(widget.api);
    _futuro = _service.listar();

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
      _futuro = _service.listar();
      _animController.reset();
      _animController.forward();
    });
    await _futuro;
  }

  Future<void> _canjear(Premio premio) async {
    final confirmar = await showDialog<bool>(
      context: context,
      builder: (context) => _DialogoConfirmacion(
        titulo: 'Canjear premio',
        contenido: '¿Canjear "${premio.nombre}" por ${premio.costoPuntos} puntos?',
        textoConfirmar: 'Canjear',
        colorConfirmar: Theme.of(context).colorScheme.primary,
        icono: Icons.card_giftcard_rounded,
      ),
    );

    if (confirmar != true) return;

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
        builder: (context) => _DialogoResultado(
          exito: !resultado.repetido,
          titulo: resultado.repetido ? 'Canje ya registrado' : '¡Canjeado!',
          mensaje: '${resultado.premio}\nTe quedan ${resultado.saldoPuntos} puntos.',
          icono: resultado.repetido
              ? Icons.info_outline_rounded
              : Icons.check_circle_rounded,
          colorIcono: resultado.repetido
              ? Theme.of(context).colorScheme.primary
              : Theme.of(context).colorScheme.tertiary,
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
    final theme = Theme.of(context);

    return Scaffold(
      backgroundColor: theme.scaffoldBackgroundColor,
      appBar: AppBar(
        title: const Text('Catálogo de premios'),
        centerTitle: true,
      ),
      body: FutureBuilder<List<Premio>>(
        future: _futuro,
        builder: (context, snapshot) {
          if (snapshot.connectionState == ConnectionState.waiting) {
            return _buildSkeleton(theme);
          }

          if (snapshot.hasError) {
            return _buildError(theme);
          }

          final premios = snapshot.data ?? const <Premio>[];

          if (premios.isEmpty) {
            return _buildVacio(theme);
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
              onRefresh: _recargar,
              child: ListView.separated(
                padding: const EdgeInsets.all(16),
                itemCount: premios.length,
                separatorBuilder: (_, __) => const SizedBox(height: 12),
                itemBuilder: (context, index) => AppListItemAnimation(
                  index: index,
                  child: _TarjetaPremio(
                    premio: premios[index],
                    enviando: _enviando.contains(premios[index].id),
                    onCanjear: () => _canjear(premios[index]),
                  ),
                ),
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
      children: List.generate(4, (i) => Padding(
        padding: const EdgeInsets.only(bottom: 12),
        child: _SkeletonPremio(theme),
      )),
    );
  }

  Widget _buildError(ThemeData theme) {
    return AppErrorState(
      mensaje: 'No se pudo cargar el catálogo',
      reintentar: _recargar,
      icono: Icons.cloud_off_rounded,
    );
  }

  Widget _buildVacio(ThemeData theme) {
    return AppEmptyState(
      icon: Icons.card_giftcard_rounded,
      titulo: 'No hay premios disponibles',
      subtitulo: 'El catálogo está vacío por ahora.\nVolvé más tarde para ver novedades.',
      accion: _recargar,
      textoAccion: 'Reintentar',
    );
  }
}

/// Tarjeta de premio mejorada
class _TarjetaPremio extends StatelessWidget {
  const _TarjetaPremio({
    required this.premio,
    required this.enviando,
    required this.onCanjear,
  });

  final Premio premio;
  final bool enviando;
  final VoidCallback onCanjear;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final disponible = premio.disponible;
    final sinStock = premio.stock <= 0;

    return AppCard(
      margin: EdgeInsets.zero,
      padding: const EdgeInsets.all(16),
      onTap: disponible && !enviando ? onCanjear : null,
      elevacion: 1,
      animarEntrada: false,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          // Header con nombre y precio
          Row(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              // Imagen placeholder del premio
              Container(
                width: 64,
                height: 64,
                decoration: BoxDecoration(
                  gradient: AppTheme.gradienteMarca,
                  borderRadius: BorderRadius.circular(16),
                ),
                child: Icon(
                  _iconoPorNombre(premio.nombre),
                  size: 30,
                  color: Colors.white,
                ),
              ),
              const SizedBox(width: 16),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      premio.nombre,
                      style: theme.textTheme.titleMedium?.copyWith(
                        fontWeight: FontWeight.w700,
                        color: theme.colorScheme.onSurface,
                      ),
                    ),
                    if (premio.descripcion.isNotEmpty) ...[
                      const SizedBox(height: 4),
                      Text(
                        premio.descripcion,
                        style: theme.textTheme.bodyMedium?.copyWith(
                          color: theme.colorScheme.onSurfaceVariant,
                        ),
                        maxLines: 2,
                        overflow: TextOverflow.ellipsis,
                      ),
                    ],
                  ],
                ),
              ),
              // Precio en puntos
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 8),
                decoration: BoxDecoration(
                  color: theme.colorScheme.primaryContainer,
                  borderRadius: BorderRadius.circular(12),
                ),
                child: Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    Icon(
                      Icons.stars_rounded,
                      size: 18,
                      color: theme.colorScheme.primary,
                    ),
                    const SizedBox(width: 6),
                    Text(
                      '${premio.costoPuntos}',
                      style: theme.textTheme.titleMedium?.copyWith(
                        fontWeight: FontWeight.w800,
                        color: theme.colorScheme.primary,
                      ),
                    ),
                    Text(
                      ' pts',
                      style: theme.textTheme.labelMedium?.copyWith(
                        fontWeight: FontWeight.w600,
                        color: theme.colorScheme.primary,
                      ),
                    ),
                  ],
                ),
              ),
            ],
          ),
          const SizedBox(height: 12),

          // Stock y estado
          Row(
            children: [
              if (sinStock)
                AppStatusChip(
                  texto: 'Sin stock',
                  estado: AppEstadoChip.error,
                  icono: Icons.inventory_2_rounded,
                )
              else if (!disponible)
                AppStatusChip(
                  texto: 'No disponible',
                  estado: AppEstadoChip.neutro,
                  icono: Icons.block_rounded,
                )
              else
                AppStatusChip(
                  texto: 'Stock: ${premio.stock}',
                  estado: AppEstadoChip.exito,
                  icono: Icons.inventory_rounded,
                ),
              const Spacer(),
              if (disponible && !sinStock)
                Text(
                  'Tocar para canjear',
                  style: theme.textTheme.labelSmall?.copyWith(
                    color: theme.colorScheme.primary,
                    fontWeight: FontWeight.w600,
                  ),
                ),
            ],
          ),

          const SizedBox(height: 12),

          // Botón canjear
          SizedBox(
            width: double.infinity,
            child: AppActionButton(
              onPressed: (disponible && !enviando) ? onCanjear : null,
              cargando: enviando,
              alto: 48,
              child: Text(
                enviando
                    ? 'Procesando...'
                    : (disponible ? 'Canjear' : 'No disponible'),
              ),
              colorFondo: disponible
                  ? theme.colorScheme.primary
                  : theme.disabledColor,
            ),
          ),
        ],
      ),
    );
  }

  IconData _iconoPorNombre(String nombre) {
    final n = nombre.toLowerCase();
    if (n.contains('café') || n.contains('cafe')) return Icons.coffee_rounded;
    if (n.contains('alfajor')) return Icons.cookie_rounded;
    if (n.contains('descuento') || n.contains('promo')) return Icons.local_offer_rounded;
    if (n.contains('medialuna') || n.contains('factura')) return Icons.bakery_dining_rounded;
    if (n.contains('pan')) return Icons.bakery_dining_rounded;
    return Icons.card_giftcard_rounded;
  }
}

/// Skeleton para premio
class _SkeletonPremio extends StatelessWidget {
  const _SkeletonPremio(this.theme);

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
                width: 64,
                height: 64,
                decoration: BoxDecoration(
                  color: theme.colorScheme.surfaceContainerHighest,
                  borderRadius: BorderRadius.circular(16),
                ),
              ),
              const SizedBox(width: 16),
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
                    const SizedBox(height: 8),
                    Container(
                      height: 16,
                      width: 180,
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
                height: 36,
                decoration: BoxDecoration(
                  color: theme.colorScheme.surfaceContainerHighest,
                  borderRadius: BorderRadius.circular(12),
                ),
              ),
            ],
          ),
          const SizedBox(height: 16),
          Container(
            height: 28,
            width: 100,
            decoration: BoxDecoration(
              color: theme.colorScheme.surfaceContainerHighest,
              borderRadius: BorderRadius.circular(12),
            ),
          ),
          const SizedBox(height: 16),
          Container(
            height: 44,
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

/// Diálogo de resultado bonito
class _DialogoResultado extends StatelessWidget {
  const _DialogoResultado({
    required this.exito,
    required this.titulo,
    required this.mensaje,
    required this.icono,
    required this.colorIcono,
  });

  final bool exito;
  final String titulo;
  final String mensaje;
  final IconData icono;
  final Color colorIcono;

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
            width: 56,
            height: 56,
            decoration: BoxDecoration(
              color: colorIcono.withValues(alpha: 0.15),
              shape: BoxShape.circle,
            ),
            child: Icon(icono, color: colorIcono, size: 28),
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
        mensaje,
        style: theme.textTheme.bodyLarge?.copyWith(
          color: theme.colorScheme.onSurfaceVariant,
          height: 1.5,
        ),
      ),
      actions: [
        FilledButton(
          onPressed: () => Navigator.pop(context),
          style: FilledButton.styleFrom(
            backgroundColor: colorIcono,
            padding: const EdgeInsets.symmetric(horizontal: 32, vertical: 14),
          ),
          child: const Text('Genial'),
        ),
      ],
    );
  }
}