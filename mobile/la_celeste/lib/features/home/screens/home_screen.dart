import 'package:flutter/material.dart';

import '../../../core/network/api_exception.dart';
import '../../../core/theme/app_theme.dart';
import '../../../core/widgets/app_widgets.dart';
import '../../../shared/models/perfil.dart';
import '../../auth/screens/login_screen.dart';
import '../../auth/services/auth_service.dart';
import '../../coupons/screens/cupones_screen.dart';
import '../../points/screens/historial_screen.dart';
import '../../rewards/screens/catalogo_screen.dart';

class HomeScreen extends StatefulWidget {
  const HomeScreen({super.key, required this.authService});

  final AuthService authService;

  @override
  State<HomeScreen> createState() => _HomeScreenState();
}

class _HomeScreenState extends State<HomeScreen>
    with SingleTickerProviderStateMixin {
  late Future<Perfil> _perfil;

  late final AnimationController _animController;
  late final Animation<double> _puntosAnim;
  late final Animation<Offset> _tarjetasAnim;
  late final Animation<double> _tarjetasOpacity;

  @override
  void initState() {
    super.initState();
    _perfil = widget.authService.perfil();

    _animController = AnimationController(
      duration: const Duration(milliseconds: 800),
      vsync: this,
    );
    _puntosAnim = Tween<double>(begin: 0, end: 1).animate(
      CurvedAnimation(
        parent: _animController,
        curve: const Interval(0.0, 0.6, curve: Curves.easeOutCubic),
      ),
    );
    _tarjetasAnim = Tween<Offset>(
      begin: const Offset(0, 0.2),
      end: Offset.zero,
    ).animate(
      CurvedAnimation(
        parent: _animController,
        curve: const Interval(0.3, 1.0, curve: Curves.easeOutCubic),
      ),
    );
    _tarjetasOpacity = Tween<double>(begin: 0.0, end: 1.0).animate(
      CurvedAnimation(
        parent: _animController,
        curve: const Interval(0.3, 1.0, curve: Curves.easeOutCubic),
      ),
    );
    _animController.forward();
  }

  @override
  void dispose() {
    _animController.dispose();
    super.dispose();
  }

  void _recargar() {
    setState(() {
      _perfil = widget.authService.perfil();
      _animController.reset();
      _animController.forward();
    });
  }

  Future<void> _navegar(Widget pantalla) async {
    await Navigator.of(context).push(
      PageRouteBuilder(
        pageBuilder: (_, __, ___) => pantalla,
        transitionsBuilder: (_, anim, __, child) =>
            SlideTransition(
              position: Tween<Offset>(
                begin: const Offset(1, 0),
                end: Offset.zero,
              ).animate(CurvedAnimation(parent: anim, curve: Curves.easeOutCubic)),
              child: FadeTransition(opacity: anim, child: child),
            ),
        transitionDuration: const Duration(milliseconds: 300),
      ),
    );
    if (mounted) _recargar();
  }

  Future<void> _irAPremios() => _navegar(
    CatalogoScreen(api: widget.authService.api),
  );

  Future<void> _irAHistorial() => _navegar(
    HistorialScreen(api: widget.authService.api),
  );

  Future<void> _irACupones() => _navegar(
    CuponesScreen(api: widget.authService.api),
  );

  Future<void> _salir() async {
    await widget.authService.cerrarSesion();
    if (!mounted) return;
    Navigator.of(context).pushReplacement(
      PageRouteBuilder(
        pageBuilder: (_, __, ___) =>
            LoginScreen(authService: widget.authService),
        transitionsBuilder: (_, anim, __, child) =>
            FadeTransition(opacity: anim, child: child),
        transitionDuration: const Duration(milliseconds: 300),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);

    return Scaffold(
      backgroundColor: theme.scaffoldBackgroundColor,
      appBar: AppBar(
        title: const Text('La Celeste'),
        actions: [
          IconButton(
            tooltip: 'Cerrar sesión',
            onPressed: _salir,
            icon: const Icon(Icons.logout_rounded),
            style: IconButton.styleFrom(
              backgroundColor: theme.colorScheme.surfaceContainerHighest,
            ),
          ),
          const SizedBox(width: 8),
        ],
      ),
      body: RefreshIndicator(
        onRefresh: () async => _recargar(),
        child: FutureBuilder<Perfil>(
          future: _perfil,
          builder: (context, snapshot) {
            if (snapshot.connectionState == ConnectionState.waiting) {
              return _buildSkeleton(theme);
            }

            if (snapshot.hasError) {
              final error = snapshot.error;
              final sinSesion = error is ApiException && error.esNoAutorizado;
              return _buildError(theme, sinSesion, error.toString());
            }

            final perfil = snapshot.data!;
            return _buildContenido(theme, perfil);
          },
        ),
      ),
    );
  }

  Widget _buildSkeleton(ThemeData theme) {
    return ListView(
      padding: const EdgeInsets.all(16),
      children: [
        _SkeletonCard(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Container(
                height: 24,
                width: 120,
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
              const SizedBox(height: 24),
              Container(
                height: 14,
                width: 80,
                decoration: BoxDecoration(
                  color: theme.colorScheme.surfaceContainerHighest,
                  borderRadius: BorderRadius.circular(8),
                ),
              ),
              const SizedBox(height: 8),
              Container(
                height: 48,
                width: 100,
                decoration: BoxDecoration(
                  color: theme.colorScheme.surfaceContainerHighest,
                  borderRadius: BorderRadius.circular(8),
                ),
              ),
            ],
          ),
        ),
        const SizedBox(height: 24),
        _SkeletonCard(
          child: Column(
            children: List.generate(3, (i) => Padding(
              padding: const EdgeInsets.symmetric(vertical: 12),
              child: Row(
                children: [
                  Container(
                    width: 48,
                    height: 48,
                    decoration: BoxDecoration(
                      color: theme.colorScheme.surfaceContainerHighest,
                      shape: BoxShape.circle,
                    ),
                  ),
                  const SizedBox(width: 16),
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Container(
                          height: 18,
                          width: 120,
                          decoration: BoxDecoration(
                            color: theme.colorScheme.surfaceContainerHighest,
                            borderRadius: BorderRadius.circular(8),
                          ),
                        ),
                        const SizedBox(height: 4),
                        Container(
                          height: 14,
                          width: 160,
                          decoration: BoxDecoration(
                            color: theme.colorScheme.surfaceContainerHighest,
                            borderRadius: BorderRadius.circular(8),
                          ),
                        ),
                      ],
                    ),
                  ),
                  Container(
                    width: 32,
                    height: 32,
                    decoration: BoxDecoration(
                      color: theme.colorScheme.surfaceContainerHighest,
                      borderRadius: BorderRadius.circular(8),
                    ),
                  ),
                ],
              ),
            )),
          ),
        ),
      ],
    );
  }

  Widget _buildError(ThemeData theme, bool sinSesion, String mensaje) {
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(32),
        child: AppErrorState(
          mensaje: sinSesion
              ? 'Tu sesión venció. Volvé a iniciar sesión.'
              : mensaje,
          reintentar: sinSesion ? _salir : _recargar,
          textoReintentar: sinSesion ? 'Ir al login' : 'Reintentar',
          icono: sinSesion ? Icons.lock_clock_rounded : Icons.cloud_off_rounded,
        ),
      ),
    );
  }

  Widget _buildContenido(ThemeData theme, Perfil perfil) {
    return CustomScrollView(
      physics: const AlwaysScrollableScrollPhysics(),
      slivers: [
        SliverToBoxAdapter(
          child: Padding(
            padding: const EdgeInsets.fromLTRB(16, 8, 16, 0),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                AnimatedBuilder(
                  animation: _animController,
                  builder: (context, child) => Opacity(
                    opacity: _tarjetasOpacity.value,
                    child: Transform.translate(
                      offset: _tarjetasAnim.value * 30,
                      child: child,
                    ),
                  ),
                  child: _TarjetaBienvenida(
                    perfil: perfil,
                    puntosAnim: _puntosAnim,
                  ),
                ),
                const SizedBox(height: 24),

                AnimatedBuilder(
                  animation: _animController,
                  builder: (context, child) => Opacity(
                    opacity: _tarjetasOpacity.value,
                    child: Transform.translate(
                      offset: _tarjetasAnim.value * 30,
                      child: child,
                    ),
                  ),
                  child: Padding(
                    padding: const EdgeInsets.only(left: 4, bottom: 12),
                    child: Text(
                      '¿Qué querés hacer?',
                      style: theme.textTheme.titleLarge?.copyWith(
                        fontWeight: FontWeight.w700,
                        color: theme.colorScheme.onSurface,
                      ),
                    ),
                  ),
                ),

                AnimatedBuilder(
                  animation: _animController,
                  builder: (context, child) => Opacity(
                    opacity: _tarjetasOpacity.value,
                    child: Transform.translate(
                      offset: _tarjetasAnim.value * 30,
                      child: child,
                    ),
                  ),
                  child: _TarjetasAcciones(
                    onPremios: _irAPremios,
                    onHistorial: _irAHistorial,
                    onCupones: _irACupones,
                    esStaff: perfil.esStaff,
                  ),
                ),
              ],
            ),
          ),
        ),
      ],
    );
  }
}

class _TarjetaBienvenida extends StatelessWidget {
  const _TarjetaBienvenida({
    required this.perfil,
    required this.puntosAnim,
  });

  final Perfil perfil;
  final Animation<double> puntosAnim;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);

    return AppCard(
      padding: const EdgeInsets.all(24),
      margin: const EdgeInsets.symmetric(horizontal: 16),
      animarEntrada: false,
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              AppAvatar(
                texto: perfil.nombreCompleto,
                tamano: 48,
                colorFondo: theme.colorScheme.primaryContainer,
                colorTexto: theme.colorScheme.onPrimaryContainer,
              ),
              const SizedBox(width: 16),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      '¡Hola, ${perfil.nombre}!',
                      style: theme.textTheme.headlineSmall?.copyWith(
                        fontWeight: FontWeight.w700,
                        color: theme.colorScheme.onSurface,
                      ),
                    ),
                    const SizedBox(height: 2),
                    Text(
                      perfil.email,
                      style: theme.textTheme.bodyMedium?.copyWith(
                        color: theme.colorScheme.onSurfaceVariant,
                      ),
                    ),
                  ],
                ),
              ),
              AppStatusChip(
                texto: perfil.rol,
                estado: perfil.esStaff
                    ? AppEstadoChip.info
                    : AppEstadoChip.neutro,
                icono: perfil.esStaff
                    ? Icons.admin_panel_settings_rounded
                    : Icons.person_rounded,
              ),
            ],
          ),
          const SizedBox(height: 24),

          AnimatedBuilder(
            animation: puntosAnim,
            builder: (context, child) {
              final valor = (perfil.saldoPuntos * puntosAnim.value).round();
              return Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    'Tus puntos',
                    style: theme.textTheme.labelLarge?.copyWith(
                      color: theme.colorScheme.onSurfaceVariant,
                      letterSpacing: 0.5,
                    ),
                  ),
                  const SizedBox(height: 8),
                  Row(
                    crossAxisAlignment: CrossAxisAlignment.baseline,
                    textBaseline: TextBaseline.alphabetic,
                    children: [
                      Text(
                        '$valor',
                        style: theme.textTheme.displayMedium?.copyWith(
                          fontWeight: FontWeight.w800,
                          color: theme.colorScheme.primary,
                          letterSpacing: -1,
                        ),
                      ),
                      const SizedBox(width: 8),
                      Padding(
                        padding: const EdgeInsets.only(bottom: 4),
                        child: Text(
                          'pts',
                          style: theme.textTheme.titleMedium?.copyWith(
                            fontWeight: FontWeight.w600,
                            color: theme.colorScheme.primary,
                          ),
                        ),
                      ),
                    ],
                  ),
                ],
              );
            },
          ),

          const SizedBox(height: 16),
          _BarraProgresoPuntos(puntos: perfil.saldoPuntos),
        ],
      ),
    );
  }
}

class _BarraProgresoPuntos extends StatelessWidget {
  const _BarraProgresoPuntos({required this.puntos});

  final int puntos;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final nivel = (puntos / 500).floor() + 1;
    final enNivel = puntos % 500;
    final progreso = enNivel / 500;

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          mainAxisAlignment: MainAxisAlignment.spaceBetween,
          children: [
            Text(
              'Nivel $nivel',
              style: theme.textTheme.labelMedium?.copyWith(
                color: theme.colorScheme.onSurfaceVariant,
                fontWeight: FontWeight.w600,
              ),
            ),
            Text(
              '$enNivel / 500 al siguiente',
              style: theme.textTheme.labelSmall?.copyWith(
                color: theme.colorScheme.onSurfaceVariant.withValues(alpha: 0.7),
              ),
            ),
          ],
        ),
        const SizedBox(height: 8),
        Container(
          height: 8,
          decoration: BoxDecoration(
            color: theme.colorScheme.surfaceContainerHighest,
            borderRadius: BorderRadius.circular(4),
          ),
          child: FractionallySizedBox(
            alignment: Alignment.centerLeft,
            widthFactor: progreso.clamp(0.0, 1.0),
            child: Container(
              decoration: BoxDecoration(
                gradient: AppTheme.gradienteMarca,
                borderRadius: BorderRadius.circular(4),
              ),
            ),
          ),
        ),
      ],
    );
  }
}

class _TarjetasAcciones extends StatelessWidget {
  const _TarjetasAcciones({
    required this.onPremios,
    required this.onHistorial,
    required this.onCupones,
    required this.esStaff,
  });

  final VoidCallback onPremios;
  final VoidCallback onHistorial;
  final VoidCallback onCupones;
  final bool esStaff;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);

    return Column(
      children: [
        _AccionCard(
          icono: Icons.card_giftcard_rounded,
          titulo: 'Canjear premios',
          subtitulo: 'Mirá el catálogo y usá tus puntos',
          color: theme.colorScheme.primary,
          onTap: onPremios,
          heroTag: 'accion_premios',
        ),
        const SizedBox(height: 12),
        _AccionCard(
          icono: Icons.receipt_long_rounded,
          titulo: 'Historial de puntos',
          subtitulo: 'Tus créditos y débitos',
          color: theme.colorScheme.tertiary,
          onTap: onHistorial,
          heroTag: 'accion_historial',
        ),
        const SizedBox(height: 12),
        _AccionCard(
          icono: Icons.confirmation_number_rounded,
          titulo: 'Mis cupones',
          subtitulo: 'Cupones asignados y su estado',
          color: const Color(0xFFFF9800),
          onTap: onCupones,
          heroTag: 'accion_cupones',
        ),
        if (esStaff) ...[
          const SizedBox(height: 12),
          _AccionCard(
            icono: Icons.admin_panel_settings_rounded,
            titulo: 'Panel Staff',
            subtitulo: 'Gestioná premios, puntos y cupones',
            color: theme.colorScheme.error,
            onTap: () {
              ScaffoldMessenger.of(context).showSnackBar(
                const SnackBar(
                  content: Text('Panel Staff próximamente'),
                ),
              );
            },
            heroTag: 'accion_staff',
            bordeColor: theme.colorScheme.error.withValues(alpha: 0.3),
          ),
        ],
      ],
    );
  }
}

class _AccionCard extends StatelessWidget {
  const _AccionCard({
    super.key,
    required this.icono,
    required this.titulo,
    required this.subtitulo,
    required this.color,
    required this.onTap,
    this.heroTag,
    this.bordeColor,
  });

  final IconData icono;
  final String titulo;
  final String subtitulo;
  final Color color;
  final VoidCallback onTap;
  final String? heroTag;
  final Color? bordeColor;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);

    return AppCard(
      margin: const EdgeInsets.symmetric(horizontal: 16),
      padding: EdgeInsets.zero,
      onTap: onTap,
      heroTag: heroTag,
      borderColor: bordeColor ?? theme.dividerColor,
      elevacion: 1,
      child: InkWell(
        onTap: onTap,
        borderRadius: BorderRadius.circular(16),
        child: Padding(
          padding: const EdgeInsets.all(20),
          child: Row(
            children: [
              Container(
                width: 56,
                height: 56,
                decoration: BoxDecoration(
                  color: color.withValues(alpha: 0.15),
                  borderRadius: BorderRadius.circular(16),
                ),
                child: Icon(
                  icono,
                  size: 28,
                  color: color,
                ),
              ),
              const SizedBox(width: 16),
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Text(
                      titulo,
                      style: theme.textTheme.titleMedium?.copyWith(
                        fontWeight: FontWeight.w700,
                        color: theme.colorScheme.onSurface,
                      ),
                    ),
                    const SizedBox(height: 2),
                    Text(
                      subtitulo,
                      style: theme.textTheme.bodyMedium?.copyWith(
                        color: theme.colorScheme.onSurfaceVariant,
                      ),
                    ),
                  ],
                ),
              ),
              Icon(
                Icons.chevron_right_rounded,
                color: theme.colorScheme.onSurfaceVariant.withValues(alpha: 0.5),
                size: 24,
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _SkeletonCard extends StatelessWidget {
  const _SkeletonCard({required this.child});

  final Widget child;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Card(
      margin: const EdgeInsets.symmetric(horizontal: 16, vertical: 8),
      elevation: 0,
      color: theme.cardColor,
      shape: RoundedRectangleBorder(
        borderRadius: BorderRadius.circular(16),
        side: BorderSide(color: theme.dividerColor),
      ),
      child: Padding(padding: const EdgeInsets.all(24), child: child),
    );
  }
}