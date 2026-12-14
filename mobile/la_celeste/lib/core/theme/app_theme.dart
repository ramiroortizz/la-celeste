import 'package:flutter/material.dart';
import 'package:flutter/cupertino.dart';

class AppTheme {
  AppTheme._();

  // Colores de marca - marrón panadería cálido
  static const Color semilla = Color(0xFF8D4B2A);
  static const Color semillaClara = Color(0xFFC47D4E);
  static const Color semillaOscura = Color(0xFF5D2E16);

  // Gradientes de marca
  static const LinearGradient gradienteMarca = LinearGradient(
    colors: [semilla, semillaClara],
    begin: Alignment.topLeft,
    end: Alignment.bottomRight,
  );

  static const LinearGradient gradienteMarcaInverso = LinearGradient(
    colors: [semillaClara, semilla],
    begin: Alignment.topLeft,
    end: Alignment.bottomRight,
  );

  static const LinearGradient gradienteFondo = LinearGradient(
    colors: [Color(0xFFFDF8F3), Color(0xFFF5EDE3)],
    begin: Alignment.topCenter,
    end: Alignment.bottomCenter,
  );

  // Sombras suaves consistentes
  static const List<BoxShadow> sombraSuave = [
    BoxShadow(
      color: Color(0x1A000000),
      blurRadius: 8,
      offset: Offset(0, 2),
    ),
  ];

  static const List<BoxShadow> sombraMedia = [
    BoxShadow(
      color: Color(0x1A000000),
      blurRadius: 16,
      offset: Offset(0, 4),
    ),
  ];

  static const List<BoxShadow> sombraFuerte = [
    BoxShadow(
      color: Color(0x26000000),
      blurRadius: 24,
      offset: Offset(0, 8),
    ),
  ];

  // Radio de esquinas consistente
  static const double radioXs = 8;
  static const double radioSm = 12;
  static const double radioMd = 16;
  static const double radioLg = 24;
  static const double radioXl = 32;

  // Espaciado consistente
  static const double espacioXs = 4;
  static const double espacioSm = 8;
  static const double espacioMd = 16;
  static const double espacioLg = 24;
  static const double espacioXl = 32;

  // Page transitions
  static const PageTransitionsTheme pageTransitions = PageTransitionsTheme(
    builders: <TargetPlatform, PageTransitionsBuilder>{
      TargetPlatform.android: CupertinoPageTransitionsBuilder(),
      TargetPlatform.iOS: CupertinoPageTransitionsBuilder(),
      TargetPlatform.windows: CupertinoPageTransitionsBuilder(),
      TargetPlatform.macOS: CupertinoPageTransitionsBuilder(),
      TargetPlatform.linux: CupertinoPageTransitionsBuilder(),
    },
  );

  static ThemeData get claro => ThemeData(
        useMaterial3: true,
        colorScheme: ColorScheme.fromSeed(
          seedColor: semilla,
          brightness: Brightness.light,
          primary: semilla,
          secondary: semillaClara,
          tertiary: const Color(0xFF2E7D32),
          error: const Color(0xFFC62828),
          surface: Colors.white,
          surfaceContainerHighest: const Color(0xFFFDF8F3),
        ),

        textTheme: const TextTheme(
          displayLarge: TextStyle(
            fontSize: 56,
            fontWeight: FontWeight.w700,
            letterSpacing: -1.5,
            height: 1.1,
          ),
          displayMedium: TextStyle(
            fontSize: 44,
            fontWeight: FontWeight.w700,
            letterSpacing: -1,
            height: 1.15,
          ),
          displaySmall: TextStyle(
            fontSize: 36,
            fontWeight: FontWeight.w700,
            letterSpacing: -0.5,
            height: 1.2,
          ),
          headlineLarge: TextStyle(
            fontSize: 32,
            fontWeight: FontWeight.w600,
            letterSpacing: -0.5,
            height: 1.25,
          ),
          headlineMedium: TextStyle(
            fontSize: 28,
            fontWeight: FontWeight.w600,
            letterSpacing: -0.25,
            height: 1.3,
          ),
          headlineSmall: TextStyle(
            fontSize: 24,
            fontWeight: FontWeight.w600,
            height: 1.35,
          ),
          titleLarge: TextStyle(
            fontSize: 22,
            fontWeight: FontWeight.w600,
            height: 1.35,
          ),
          titleMedium: TextStyle(
            fontSize: 18,
            fontWeight: FontWeight.w600,
            height: 1.4,
          ),
          titleSmall: TextStyle(
            fontSize: 16,
            fontWeight: FontWeight.w600,
            height: 1.45,
          ),
          labelLarge: TextStyle(
            fontSize: 14,
            fontWeight: FontWeight.w600,
            letterSpacing: 0.1,
            height: 1.5,
          ),
          labelMedium: TextStyle(
            fontSize: 12,
            fontWeight: FontWeight.w500,
            letterSpacing: 0.5,
            height: 1.5,
          ),
          labelSmall: TextStyle(
            fontSize: 11,
            fontWeight: FontWeight.w500,
            letterSpacing: 0.5,
            height: 1.5,
          ),
          bodyLarge: TextStyle(
            fontSize: 16,
            fontWeight: FontWeight.w400,
            height: 1.5,
          ),
          bodyMedium: TextStyle(
            fontSize: 14,
            fontWeight: FontWeight.w400,
            height: 1.5,
          ),
          bodySmall: TextStyle(
            fontSize: 12,
            fontWeight: FontWeight.w400,
            height: 1.5,
          ),
        ).apply(
          bodyColor: const Color(0xFF2D1B0E),
          displayColor: const Color(0xFF2D1B0E),
        ),

        scaffoldBackgroundColor: const Color(0xFFFDF8F3),

        appBarTheme: AppBarTheme(
          elevation: 0,
          scrolledUnderElevation: 1,
          surfaceTintColor: Colors.transparent,
          backgroundColor: Colors.white,
          foregroundColor: const Color(0xFF2D1B0E),
          centerTitle: true,
          titleTextStyle: const TextStyle(
            fontSize: 20,
            fontWeight: FontWeight.w700,
            color: Color(0xFF2D1B0E),
            letterSpacing: -0.25,
          ),
          iconTheme: const IconThemeData(
            color: Color(0xFF2D1B0E),
            size: 24,
          ),
          actionsIconTheme: const IconThemeData(
            color: Color(0xFF2D1B0E),
            size: 24,
          ),
        ),

        cardTheme: CardThemeData(
          elevation: 0,
          shadowColor: Colors.transparent,
          surfaceTintColor: Colors.transparent,
          color: Colors.white,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(radioMd),
            side: BorderSide(
              color: const Color(0xFFE8DDD4),
              width: 1,
            ),
          ),
          margin: const EdgeInsets.symmetric(
            horizontal: espacioMd,
            vertical: espacioSm,
          ),
        ),

        inputDecorationTheme: InputDecorationTheme(
          filled: true,
          fillColor: const Color(0xFFFDF8F3),
          contentPadding: const EdgeInsets.symmetric(
            horizontal: espacioMd,
            vertical: espacioMd,
          ),
          border: OutlineInputBorder(
            borderRadius: BorderRadius.circular(radioSm),
            borderSide: BorderSide(
              color: const Color(0xFFE8DDD4),
              width: 1.5,
            ),
          ),
          enabledBorder: OutlineInputBorder(
            borderRadius: BorderRadius.circular(radioSm),
            borderSide: BorderSide(
              color: const Color(0xFFE8DDD4),
              width: 1.5,
            ),
          ),
          focusedBorder: OutlineInputBorder(
            borderRadius: BorderRadius.circular(radioSm),
            borderSide: BorderSide(
              color: semilla,
              width: 2,
            ),
          ),
          errorBorder: OutlineInputBorder(
            borderRadius: BorderRadius.circular(radioSm),
            borderSide: BorderSide(
              color: Color(0xFFC62828),
              width: 1.5,
            ),
          ),
          focusedErrorBorder: OutlineInputBorder(
            borderRadius: BorderRadius.circular(radioSm),
            borderSide: BorderSide(
              color: Color(0xFFC62828),
              width: 2,
            ),
          ),
          labelStyle: TextStyle(
            color: const Color(0xFF8D6B4E),
            fontSize: 16,
            fontWeight: FontWeight.w400,
          ),
          floatingLabelStyle: TextStyle(
            color: semilla,
            fontSize: 14,
            fontWeight: FontWeight.w600,
          ),
          hintStyle: TextStyle(
            color: const Color(0xFFA8957E),
            fontSize: 16,
            fontWeight: FontWeight.w400,
          ),
          errorStyle: TextStyle(
            color: Color(0xFFC62828),
            fontSize: 12,
            fontWeight: FontWeight.w500,
          ),
          prefixIconColor: WidgetStateColor.resolveWith((states) =>
            states.contains(WidgetState.focused) ? semilla : const Color(0xFF8D6B4E)
          ),
          suffixIconColor: WidgetStateColor.resolveWith((states) =>
            states.contains(WidgetState.focused) ? semilla : const Color(0xFF8D6B4E)
          ),
        ),

        filledButtonTheme: FilledButtonThemeData(
          style: FilledButton.styleFrom(
            backgroundColor: semilla,
            foregroundColor: Colors.white,
            minimumSize: const Size.fromHeight(52),
            padding: const EdgeInsets.symmetric(
              horizontal: espacioLg,
              vertical: espacioMd,
            ),
            shape: RoundedRectangleBorder(
              borderRadius: BorderRadius.circular(radioSm),
            ),
            textStyle: const TextStyle(
              fontSize: 16,
              fontWeight: FontWeight.w600,
              letterSpacing: 0.25,
            ),
            elevation: 0,
            shadowColor: Colors.transparent,
          ).copyWith(
            overlayColor: WidgetStateProperty.resolveWith((states) {
              if (states.contains(WidgetState.pressed)) {
                return semillaOscura.withValues(alpha: 0.1);
              }
              if (states.contains(WidgetState.hovered)) {
                return semillaOscura.withValues(alpha: 0.05);
              }
              return null;
            }),
            backgroundColor: WidgetStateProperty.resolveWith((states) {
              if (states.contains(WidgetState.disabled)) {
                return const Color(0xFFBFAB9A);
              }
              return semilla;
            }),
            foregroundColor: WidgetStateProperty.resolveWith((states) {
              if (states.contains(WidgetState.disabled)) {
                return Colors.white.withValues(alpha: 0.7);
              }
              return Colors.white;
            }),
          ),
        ),

        outlinedButtonTheme: OutlinedButtonThemeData(
          style: OutlinedButton.styleFrom(
            foregroundColor: semilla,
            minimumSize: const Size.fromHeight(52),
            padding: const EdgeInsets.symmetric(
              horizontal: espacioLg,
              vertical: espacioMd,
            ),
            shape: RoundedRectangleBorder(
              borderRadius: BorderRadius.circular(radioSm),
            ),
            textStyle: const TextStyle(
              fontSize: 16,
              fontWeight: FontWeight.w600,
              letterSpacing: 0.25,
            ),
            side: BorderSide(
              color: semilla,
              width: 1.5,
            ),
          ).copyWith(
            overlayColor: WidgetStateProperty.resolveWith((states) {
              if (states.contains(WidgetState.pressed)) {
                return semilla.withValues(alpha: 0.1);
              }
              if (states.contains(WidgetState.hovered)) {
                return semilla.withValues(alpha: 0.05);
              }
              return null;
            }),
          ),
        ),

        textButtonTheme: TextButtonThemeData(
          style: TextButton.styleFrom(
            foregroundColor: semilla,
            padding: const EdgeInsets.symmetric(
              horizontal: espacioMd,
              vertical: espacioSm,
            ),
            shape: RoundedRectangleBorder(
              borderRadius: BorderRadius.circular(radioSm),
            ),
            textStyle: const TextStyle(
              fontSize: 14,
              fontWeight: FontWeight.w600,
              letterSpacing: 0.25,
            ),
          ).copyWith(
            overlayColor: WidgetStateProperty.resolveWith((states) {
              if (states.contains(WidgetState.pressed)) {
                return semilla.withValues(alpha: 0.1);
              }
              return null;
            }),
          ),
        ),

        chipTheme: ChipThemeData(
          backgroundColor: const Color(0xFFF5EDE3),
          disabledColor: const Color(0xFFE8DDD4),
          selectedColor: semilla.withValues(alpha: 0.15),
          secondarySelectedColor: semilla,
          padding: const EdgeInsets.symmetric(
            horizontal: espacioSm,
            vertical: espacioXs,
          ),
          labelStyle: const TextStyle(
            fontSize: 13,
            fontWeight: FontWeight.w500,
            color: Color(0xFF2D1B0E),
          ),
          secondaryLabelStyle: const TextStyle(
            fontSize: 13,
            fontWeight: FontWeight.w600,
            color: Colors.white,
          ),
          brightness: Brightness.light,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(radioXs),
            side: BorderSide(
              color: const Color(0xFFE8DDD4),
              width: 1,
            ),
          ),
        ),

        dividerTheme: DividerThemeData(
          color: const Color(0xFFE8DDD4),
          thickness: 1,
          space: 1,
        ),

        listTileTheme: ListTileThemeData(
          contentPadding: const EdgeInsets.symmetric(
            horizontal: espacioMd,
            vertical: espacioXs,
          ),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(radioSm),
          ),
          tileColor: Colors.transparent,
          selectedTileColor: semilla.withValues(alpha: 0.08),
          iconColor: const Color(0xFF8D6B4E),
          textColor: const Color(0xFF2D1B0E),
          titleTextStyle: const TextStyle(
            fontSize: 16,
            fontWeight: FontWeight.w500,
            color: Color(0xFF2D1B0E),
            height: 1.4,
          ),
          subtitleTextStyle: const TextStyle(
            fontSize: 13,
            fontWeight: FontWeight.w400,
            color: Color(0xFF8D6B4E),
            height: 1.4,
          ),
          leadingAndTrailingTextStyle: const TextStyle(
            fontSize: 14,
            fontWeight: FontWeight.w500,
            color: Color(0xFF8D6B4E),
          ),
        ),

        dialogTheme: DialogThemeData(
          elevation: 0,
          shadowColor: Colors.transparent,
          surfaceTintColor: Colors.transparent,
          backgroundColor: Colors.white,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(radioLg),
          ),
          titleTextStyle: const TextStyle(
            fontSize: 20,
            fontWeight: FontWeight.w700,
            color: Color(0xFF2D1B0E),
          ),
          contentTextStyle: const TextStyle(
            fontSize: 15,
            fontWeight: FontWeight.w400,
            color: Color(0xFF5D4E3D),
            height: 1.5,
          ),
        ),

        snackBarTheme: SnackBarThemeData(
          behavior: SnackBarBehavior.floating,
          backgroundColor: const Color(0xFF2D1B0E),
          contentTextStyle: const TextStyle(
            fontSize: 14,
            fontWeight: FontWeight.w400,
            color: Colors.white,
            height: 1.4,
          ),
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(radioSm),
          ),
          elevation: 4,
        ),

        bottomSheetTheme: BottomSheetThemeData(
          elevation: 0,
          shadowColor: Colors.transparent,
          surfaceTintColor: Colors.transparent,
          backgroundColor: Colors.white,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.vertical(
              top: Radius.circular(radioLg),
            ),
          ),
          modalBackgroundColor: Colors.white,
          clipBehavior: Clip.antiAlias,
        ),

        floatingActionButtonTheme: FloatingActionButtonThemeData(
          backgroundColor: semilla,
          foregroundColor: Colors.white,
          elevation: 4,
          focusElevation: 6,
          hoverElevation: 6,
          shape: RoundedRectangleBorder(
            borderRadius: BorderRadius.circular(radioMd),
          ),
        ),

        progressIndicatorTheme: ProgressIndicatorThemeData(
          color: semilla,
          linearTrackColor: const Color(0xFFE8DDD4),
          circularTrackColor: const Color(0xFFE8DDD4),
        ),

        dividerColor: const Color(0xFFE8DDD4),

        focusColor: semilla.withValues(alpha: 0.12),
        hoverColor: semilla.withValues(alpha: 0.08),
        highlightColor: semilla.withValues(alpha: 0.1),
        splashColor: semilla.withValues(alpha: 0.15),

        pageTransitionsTheme: pageTransitions,

        extensions: <ThemeExtension<dynamic>>[
          AppThemeColors(
            semilla: semilla,
            semillaClara: semillaClara,
            semillaOscura: semillaOscura,
          ),
        ],
      );
}

/// ThemeExtension para exponer colores de marca a toda la app
@immutable
class AppThemeColors extends ThemeExtension<AppThemeColors> {
  const AppThemeColors({
    required this.semilla,
    required this.semillaClara,
    required this.semillaOscura,
  });

  final Color semilla;
  final Color semillaClara;
  final Color semillaOscura;

  @override
  AppThemeColors copyWith({
    Color? semilla,
    Color? semillaClara,
    Color? semillaOscura,
  }) {
    return AppThemeColors(
      semilla: semilla ?? this.semilla,
      semillaClara: semillaClara ?? this.semillaClara,
      semillaOscura: semillaOscura ?? this.semillaOscura,
    );
  }

  @override
  AppThemeColors lerp(ThemeExtension<AppThemeColors>? other, double t) {
    if (other is! AppThemeColors) return this;
    return AppThemeColors(
      semilla: Color.lerp(semilla, other.semilla, t)!,
      semillaClara: Color.lerp(semillaClara, other.semillaClara, t)!,
      semillaOscura: Color.lerp(semillaOscura, other.semillaOscura, t)!,
    );
  }
}

/// Helper para acceder a los colores de marca desde cualquier BuildContext
extension AppThemeColorsContext on BuildContext {
  AppThemeColors get marcaColors => Theme.of(this).extension<AppThemeColors>()!;
}