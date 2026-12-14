import 'package:flutter/material.dart';
import 'package:flutter/animation.dart';

/// Widgets compartidos para UI consistente en toda la app

/// Estado de carga elegante con marca
class AppLoading extends StatelessWidget {
  const AppLoading({
    super.key,
    this.size = 28,
    this.color,
    this.strokeWidth = 3,
  });

  final double size;
  final Color? color;
  final double strokeWidth;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Center(
      child: SizedBox(
        width: size,
        height: size,
        child: CircularProgressIndicator(
          strokeWidth: strokeWidth,
          valueColor: AlwaysStoppedAnimation<Color>(
            color ?? theme.colorScheme.primary,
          ),
        ),
      ),
    );
  }
}

/// Estado vacío ilustrado
class AppEmptyState extends StatelessWidget {
  const AppEmptyState({
    super.key,
    required this.icon,
    required this.titulo,
    this.subtitulo,
    this.accion,
    this.textoAccion,
    this.iconSize = 80,
    this.espaciado = 24,
  });

  final IconData icon;
  final String titulo;
  final String? subtitulo;
  final VoidCallback? accion;
  final String? textoAccion;
  final double iconSize;
  final double espaciado;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(32),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Container(
              width: iconSize + 24,
              height: iconSize + 24,
              decoration: BoxDecoration(
                color: theme.colorScheme.primaryContainer.withValues(alpha: 0.3),
                shape: BoxShape.circle,
              ),
              child: Center(
                child: Icon(
                  icon,
                  size: iconSize,
                  color: theme.colorScheme.primary,
                ),
              ),
            ),
            SizedBox(height: espaciado),
            Text(
              titulo,
              textAlign: TextAlign.center,
              style: theme.textTheme.headlineSmall?.copyWith(
                fontWeight: FontWeight.w700,
                color: theme.colorScheme.onSurface,
              ),
            ),
            if (subtitulo != null) ...[
              SizedBox(height: 12),
              Text(
                subtitulo!,
                textAlign: TextAlign.center,
                style: theme.textTheme.bodyMedium?.copyWith(
                  color: theme.colorScheme.onSurfaceVariant,
                  height: 1.5,
                ),
              ),
            ],
            if (accion != null && textoAccion != null) ...[
              SizedBox(height: espaciado),
              FilledButton.icon(
                onPressed: accion,
                icon: const Icon(Icons.refresh, size: 20),
                label: Text(textoAccion!),
                style: FilledButton.styleFrom(
                  padding: const EdgeInsets.symmetric(
                    horizontal: 24,
                    vertical: 14,
                  ),
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }
}

/// Estado de error ilustrado
class AppErrorState extends StatelessWidget {
  const AppErrorState({
    super.key,
    required this.mensaje,
    this.reintentar,
    this.textoReintentar = 'Reintentar',
    this.icono = Icons.cloud_off_rounded,
  });

  final String mensaje;
  final VoidCallback? reintentar;
  final String textoReintentar;
  final IconData icono;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Center(
      child: Padding(
        padding: const EdgeInsets.all(32),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Container(
              width: 104,
              height: 104,
              decoration: BoxDecoration(
                color: theme.colorScheme.errorContainer.withValues(alpha: 0.3),
                shape: BoxShape.circle,
              ),
              child: Icon(
                icono,
                size: 48,
                color: theme.colorScheme.error,
              ),
            ),
            const SizedBox(height: 24),
            Text(
              'Ups, algo salió mal',
              textAlign: TextAlign.center,
              style: theme.textTheme.headlineSmall?.copyWith(
                fontWeight: FontWeight.w700,
                color: theme.colorScheme.onSurface,
              ),
            ),
            const SizedBox(height: 12),
            Text(
              mensaje,
              textAlign: TextAlign.center,
              style: theme.textTheme.bodyMedium?.copyWith(
                color: theme.colorScheme.onSurfaceVariant,
                height: 1.5,
              ),
            ),
            if (reintentar != null) ...[
              const SizedBox(height: 24),
              FilledButton.icon(
                onPressed: reintentar,
                icon: const Icon(Icons.refresh_rounded, size: 20),
                label: Text(textoReintentar),
                style: FilledButton.styleFrom(
                  padding: const EdgeInsets.symmetric(
                    horizontal: 24,
                    vertical: 14,
                  ),
                ),
              ),
            ],
          ],
        ),
      ),
    );
  }
}

/// Tarjeta base con animación de entrada
class AppCard extends StatefulWidget {
  const AppCard({
    super.key,
    required this.child,
    this.padding = const EdgeInsets.all(16),
    this.margin,
    this.onTap,
    this.heroTag,
    this.color,
    this.borderColor,
    this.elevacion = 0,
    this.animarEntrada = true,
    this.retrasoAnimacion = Duration.zero,
  });

  final Widget child;
  final EdgeInsetsGeometry padding;
  final EdgeInsetsGeometry? margin;
  final VoidCallback? onTap;
  final String? heroTag;
  final Color? color;
  final Color? borderColor;
  final double elevacion;
  final bool animarEntrada;
  final Duration retrasoAnimacion;

  @override
  State<AppCard> createState() => _AppCardState();
}

class _AppCardState extends State<AppCard> with SingleTickerProviderStateMixin {
  late final AnimationController _controller;
  late final Animation<double> _escala;
  late final Animation<double> _opacidad;
  late final Animation<Offset> _desplazamiento;

  @override
  void initState() {
    super.initState();
    _controller = AnimationController(
      duration: const Duration(milliseconds: 400),
      vsync: this,
    );
    _escala = Tween<double>(begin: 0.95, end: 1.0).animate(
      CurvedAnimation(parent: _controller, curve: Curves.easeOutCubic),
    );
    _opacidad = Tween<double>(begin: 0.0, end: 1.0).animate(
      CurvedAnimation(parent: _controller, curve: Curves.easeOutCubic),
    );
    _desplazamiento = Tween<Offset>(
      begin: const Offset(0, 0.1),
      end: Offset.zero,
    ).animate(CurvedAnimation(parent: _controller, curve: Curves.easeOutCubic));

    if (widget.animarEntrada) {
      Future.delayed(widget.retrasoAnimacion, () {
        if (mounted) _controller.forward();
      });
    } else {
      _controller.value = 1.0;
    }
  }

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);

    Widget card = AnimatedBuilder(
      animation: _controller,
      builder: (context, child) => Transform.translate(
        offset: _desplazamiento.value * 20,
        child: Opacity(
          opacity: _opacidad.value,
          child: Transform.scale(
            scale: _escala.value,
            child: child,
          ),
        ),
      ),
      child: _buildCard(theme),
    );

    if (widget.heroTag != null) {
      card = Hero(tag: widget.heroTag!, child: card);
    }

    return card;
  }

  Widget _buildCard(ThemeData theme) {
    final cardWidget = Container(
      margin: widget.margin,
      decoration: BoxDecoration(
        color: widget.color ?? theme.cardColor,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(
          color: widget.borderColor ?? theme.dividerColor,
          width: 1,
        ),
        boxShadow: widget.elevacion > 0
            ? [
                BoxShadow(
                  color: Colors.black.withValues(alpha: 0.06),
                  blurRadius: widget.elevacion * 2,
                  offset: Offset(0, widget.elevacion),
                ),
              ]
            : null,
      ),
      child: Material(
        color: Colors.transparent,
        borderRadius: BorderRadius.circular(16),
        child: InkWell(
          onTap: widget.onTap,
          borderRadius: BorderRadius.circular(16),
          child: Padding(padding: widget.padding, child: widget.child),
        ),
      ),
    );

    return cardWidget;
  }
}

/// Botón de acción principal con estados
class AppActionButton extends StatefulWidget {
  const AppActionButton({
    super.key,
    required this.onPressed,
    required this.child,
    this.cargando = false,
    this.iconoCargando,
    this.anchoCompleto = true,
    this.alto = 52,
    this.colorFondo,
    this.colorTexto,
    this.bordeRadius = 12,
    this.paddingHorizontal = 24,
    this.elevacion = 0,
  });

  final VoidCallback? onPressed;
  final Widget child;
  final bool cargando;
  final Widget? iconoCargando;
  final bool anchoCompleto;
  final double alto;
  final Color? colorFondo;
  final Color? colorTexto;
  final double bordeRadius;
  final double paddingHorizontal;
  final double elevacion;

  @override
  State<AppActionButton> createState() => _AppActionButtonState();
}

class _AppActionButtonState extends State<AppActionButton>
    with SingleTickerProviderStateMixin {
  late final AnimationController _controller;
  late final Animation<double> _escala;

  @override
  void initState() {
    super.initState();
    _controller = AnimationController(
      duration: const Duration(milliseconds: 100),
      vsync: this,
    );
    _escala = Tween<double>(begin: 1.0, end: 0.98).animate(
      CurvedAnimation(parent: _controller, curve: Curves.easeInOut),
    );
  }

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  void _onTapDown(_) => _controller.forward();
  void _onTapUp(_) => _controller.reverse();
  void _onTapCancel() => _controller.reverse();

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final habilitado = widget.onPressed != null && !widget.cargando;

    return AnimatedBuilder(
      animation: _controller,
      builder: (context, child) => Transform.scale(
        scale: _escala.value,
        child: child,
      ),
      child: GestureDetector(
        onTapDown: habilitado ? _onTapDown : null,
        onTapUp: habilitado ? _onTapUp : null,
        onTapCancel: habilitado ? _onTapCancel : null,
        onTap: habilitado ? widget.onPressed : null,
        child: AnimatedContainer(
          duration: const Duration(milliseconds: 200),
          curve: Curves.easeOutCubic,
          width: widget.anchoCompleto ? double.infinity : null,
          height: widget.alto,
          decoration: BoxDecoration(
            color: habilitado
                ? (widget.colorFondo ?? theme.colorScheme.primary)
                : theme.disabledColor,
            borderRadius: BorderRadius.circular(widget.bordeRadius),
            boxShadow: widget.elevacion > 0 && habilitado
                ? [
                    BoxShadow(
                      color: (widget.colorFondo ?? theme.colorScheme.primary)
                          .withValues(alpha: 0.3),
                      blurRadius: widget.elevacion * 2,
                      offset: Offset(0, widget.elevacion),
                    ),
                  ]
                : null,
          ),
          padding: EdgeInsets.symmetric(horizontal: widget.paddingHorizontal),
          child: Center(
            child: widget.cargando
                ? (widget.iconoCargando ??
                    SizedBox(
                      width: 22,
                      height: 22,
                      child: CircularProgressIndicator(
                        strokeWidth: 2.5,
                        valueColor: AlwaysStoppedAnimation<Color>(
                          widget.colorTexto ?? theme.colorScheme.onPrimary,
                        ),
                      ),
                    ))
                : DefaultTextStyle.merge(
                    style: TextStyle(
                      color: widget.colorTexto ??
                          theme.colorScheme.onPrimary,
                      fontSize: 16,
                      fontWeight: FontWeight.w600,
                      letterSpacing: 0.25,
                    ),
                    child: widget.child,
                  ),
          ),
        ),
      ),
    );
  }
}

/// Chip de estado con colores semánticos
class AppStatusChip extends StatelessWidget {
  const AppStatusChip({
    super.key,
    required this.texto,
    required this.estado,
    this.icono,
    this.tamano = 12,
    this.peso = FontWeight.w600,
  });

  final String texto;
  final AppEstadoChip estado;
  final IconData? icono;
  final double tamano;
  final FontWeight peso;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final (colorFondo, colorTexto, colorIcono) = switch (estado) {
      AppEstadoChip.exito => (
          theme.colorScheme.tertiaryContainer,
          theme.colorScheme.onTertiaryContainer,
          theme.colorScheme.tertiary,
        ),
      AppEstadoChip.advertencia => (
          const Color(0xFFFFF3E0),
          const Color(0xFFE65100),
          const Color(0xFFF57C00),
        ),
      AppEstadoChip.error => (
          theme.colorScheme.errorContainer,
          theme.colorScheme.onErrorContainer,
          theme.colorScheme.error,
        ),
      AppEstadoChip.neutro => (
          theme.colorScheme.surfaceContainerHighest,
          theme.colorScheme.onSurfaceVariant,
          theme.colorScheme.onSurfaceVariant,
        ),
      AppEstadoChip.info => (
          theme.colorScheme.primaryContainer,
          theme.colorScheme.onPrimaryContainer,
          theme.colorScheme.primary,
        ),
    };

    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
      decoration: BoxDecoration(
        color: colorFondo,
        borderRadius: BorderRadius.circular(12),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          if (icono != null) ...[
            Icon(icono, size: 14, color: colorIcono),
            const SizedBox(width: 4),
          ],
          Text(
            texto,
            style: TextStyle(
              color: colorTexto,
              fontSize: tamano,
              fontWeight: peso,
              letterSpacing: 0.25,
            ),
          ),
        ],
      ),
    );
  }
}

enum AppEstadoChip { exito, advertencia, error, neutro, info }

/// Avatar con iniciales o icono
class AppAvatar extends StatelessWidget {
  const AppAvatar({
    super.key,
    this.texto,
    this.icono,
    this.tamano = 40,
    this.colorFondo,
    this.colorTexto,
    this.fuente,
  });

  final String? texto;
  final IconData? icono;
  final double tamano;
  final Color? colorFondo;
  final Color? colorTexto;
  final TextStyle? fuente;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final iniciales = texto != null && texto!.isNotEmpty
        ? texto!.trim().split(' ').take(2).map((e) => e[0]).join().toUpperCase()
        : null;

    return CircleAvatar(
      radius: tamano / 2,
      backgroundColor: colorFondo ?? theme.colorScheme.primaryContainer,
      child: iniciales != null
          ? Text(
              iniciales,
              style: (fuente ?? theme.textTheme.titleMedium)?.copyWith(
                color: colorTexto ?? theme.colorScheme.onPrimaryContainer,
                fontWeight: FontWeight.w700,
              ),
            )
          : Icon(
              icono ?? Icons.person_rounded,
              size: tamano * 0.55,
              color: colorTexto ?? theme.colorScheme.onPrimaryContainer,
            ),
    );
  }
}

/// Separador elegante
class AppDivider extends StatelessWidget {
  const AppDivider({
    super.key,
    this.indent = 0,
    this.endIndent = 0,
    this.grosor = 1,
    this.color,
  });

  final double indent;
  final double endIndent;
  final double grosor;
  final Color? color;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    return Padding(
      padding: EdgeInsets.only(left: indent, right: endIndent),
      child: Divider(
        height: grosor,
        thickness: grosor,
        color: color ?? theme.dividerColor,
        indent: 0,
        endIndent: 0,
      ),
    );
  }
}

/// Espaciado vertical consistente
class AppGap extends StatelessWidget {
  const AppGap(this.tamano, {super.key});

  final double tamano;

  @override
  Widget build(BuildContext context) => SizedBox(height: tamano);

  static const xs = AppGap(4);
  static const sm = AppGap(8);
  static const md = AppGap(16);
  static const lg = AppGap(24);
  static const xl = AppGap(32);
  static const xxl = AppGap(48);
}

/// Contenedor de página con fondo sutil
class AppPage extends StatelessWidget {
  const AppPage({
    super.key,
    required this.child,
    this.padding = const EdgeInsets.all(16),
    this.seguro = true,
    this.colorFondo,
  });

  final Widget child;
  final EdgeInsetsGeometry padding;
  final bool seguro;
  final Color? colorFondo;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final contenido = Padding(
      padding: padding,
      child: child,
    );

    final cuerpo = colorFondo != null
        ? ColoredBox(color: colorFondo!, child: contenido)
        : contenido;

    if (seguro) {
      return SafeArea(child: cuerpo);
    }
    return cuerpo;
  }
}

/// Animación de entrada para listas
class AppListItemAnimation extends StatefulWidget {
  const AppListItemAnimation({
    super.key,
    required this.child,
    required this.index,
    this.retrasoBase = const Duration(milliseconds: 50),
    this.duracion = const Duration(milliseconds: 400),
  });

  final Widget child;
  final int index;
  final Duration retrasoBase;
  final Duration duracion;

  @override
  State<AppListItemAnimation> createState() => _AppListItemAnimationState();
}

class _AppListItemAnimationState extends State<AppListItemAnimation>
    with SingleTickerProviderStateMixin {
  late final AnimationController _controller;
  late final Animation<double> _opacidad;
  late final Animation<Offset> _desplazamiento;

  @override
  void initState() {
    super.initState();
    _controller = AnimationController(
      duration: widget.duracion,
      vsync: this,
    );
    _opacidad = Tween<double>(begin: 0.0, end: 1.0).animate(
      CurvedAnimation(parent: _controller, curve: Curves.easeOutCubic),
    );
    _desplazamiento = Tween<Offset>(
      begin: const Offset(0, 0.15),
      end: Offset.zero,
    ).animate(CurvedAnimation(parent: _controller, curve: Curves.easeOutCubic));

    Future.delayed(widget.retrasoBase * widget.index, () {
      if (mounted) _controller.forward();
    });
  }

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return AnimatedBuilder(
      animation: _controller,
      builder: (context, child) => Opacity(
        opacity: _opacidad.value,
        child: Transform.translate(
          offset: _desplazamiento.value * 30,
          child: child,
        ),
      ),
      child: widget.child,
    );
  }
}

/// Badge numérico (para contadores)
class AppBadge extends StatelessWidget {
  const AppBadge({
    super.key,
    required this.contador,
    this.tamano = 18,
    this.colorFondo,
    this.colorTexto,
    this.maxContador = 99,
  });

  final int contador;
  final double tamano;
  final Color? colorFondo;
  final Color? colorTexto;
  final int maxContador;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);
    final mostrar = contador > 0;
    if (!mostrar) return const SizedBox.shrink();

    final texto = contador > maxContador ? '$maxContador+' : contador.toString();

    return Container(
      padding: EdgeInsets.symmetric(
        horizontal: tamano * 0.45,
        vertical: tamano * 0.15,
      ),
      constraints: BoxConstraints(
        minWidth: tamano,
        minHeight: tamano,
      ),
      decoration: BoxDecoration(
        color: colorFondo ?? theme.colorScheme.error,
        borderRadius: BorderRadius.circular(tamano / 2),
      ),
      child: Center(
        child: Text(
          texto,
          style: TextStyle(
            color: colorTexto ?? Colors.white,
            fontSize: tamano * 0.55,
            fontWeight: FontWeight.w700,
            height: 1,
          ),
        ),
      ),
    );
  }
}