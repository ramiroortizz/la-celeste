import 'package:flutter/material.dart';

import '../../../core/network/api_exception.dart';
import '../../../shared/models/perfil.dart';
import '../../auth/screens/login_screen.dart';
import '../../auth/services/auth_service.dart';

class HomeScreen extends StatefulWidget {
  const HomeScreen({super.key, required this.authService});

  final AuthService authService;

  @override
  State<HomeScreen> createState() => _HomeScreenState();
}

class _HomeScreenState extends State<HomeScreen> {
  late Future<Perfil> _perfil;

  @override
  void initState() {
    super.initState();
    _perfil = widget.authService.perfil();
  }

  void _recargar() {
    setState(() {
      _perfil = widget.authService.perfil();
    });
  }

  Future<void> _salir() async {
    await widget.authService.cerrarSesion();

    if (!mounted) return;

    Navigator.of(context).pushReplacement(
      MaterialPageRoute(
        builder: (_) => LoginScreen(authService: widget.authService),
      ),
    );
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('La Celeste'),
        actions: [
          IconButton(
            tooltip: 'Cerrar sesión',
            onPressed: _salir,
            icon: const Icon(Icons.logout),
          ),
        ],
      ),
      body: FutureBuilder<Perfil>(
        future: _perfil,
        builder: (context, snapshot) {
          if (snapshot.connectionState == ConnectionState.waiting) {
            return const Center(child: CircularProgressIndicator());
          }

          if (snapshot.hasError) {
            final error = snapshot.error;
            final sinSesion = error is ApiException && error.esNoAutorizado;

            return Center(
              child: Padding(
                padding: const EdgeInsets.all(24),
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    const Icon(Icons.cloud_off, size: 56),
                    const SizedBox(height: 16),
                    Text(
                      sinSesion
                          ? 'Tu sesión venció. Volvé a iniciar sesión.'
                          : '$error',
                      textAlign: TextAlign.center,
                    ),
                    const SizedBox(height: 24),
                    FilledButton(
                      onPressed: sinSesion ? _salir : _recargar,
                      child: Text(sinSesion ? 'Ir al login' : 'Reintentar'),
                    ),
                  ],
                ),
              ),
            );
          }

          final perfil = snapshot.data!;

          return RefreshIndicator(
            onRefresh: () async => _recargar(),
            child: ListView(
              padding: const EdgeInsets.all(16),
              children: [
                Card(
                  child: Padding(
                    padding: const EdgeInsets.all(20),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(
                          'Hola, ${perfil.nombre}',
                          style: Theme.of(context).textTheme.titleLarge,
                        ),
                        const SizedBox(height: 4),
                        Text(
                          perfil.email,
                          style: Theme.of(context).textTheme.bodySmall,
                        ),
                        const SizedBox(height: 20),
                        Text(
                          'Saldo de puntos',
                          style: Theme.of(context).textTheme.labelLarge,
                        ),
                        Text(
                          '${perfil.saldoPuntos}',
                          style: Theme.of(context)
                              .textTheme
                              .displaySmall
                              ?.copyWith(fontWeight: FontWeight.bold),
                        ),
                        const SizedBox(height: 8),
                        Chip(
                          avatar: const Icon(Icons.badge_outlined, size: 18),
                          label: Text(perfil.rol),
                        ),
                      ],
                    ),
                  ),
                ),
                const SizedBox(height: 24),
                Text(
                  'Próximamente',
                  style: Theme.of(context).textTheme.titleMedium,
                ),
                const SizedBox(height: 8),
                const Text(
                  'Catálogo de premios, canjes, historial y cupones. '
                  'Lo que ves ahora viene de la base de datos real.',
                ),
              ],
            ),
          );
        },
      ),
    );
  }
}