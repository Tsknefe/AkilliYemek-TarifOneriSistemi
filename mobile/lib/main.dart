import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:flutter_localizations/flutter_localizations.dart';
import 'package:flutter_secure_storage/flutter_secure_storage.dart';

import 'api.dart';
import 'screens/auth_screen.dart';
import 'screens/cook_screen.dart';
import 'screens/plan_screen.dart';
import 'screens/profile_screen.dart';
import 'screens/recipes_screen.dart';
import 'theme.dart';
import 'widgets.dart';

const _configuredUrl = String.fromEnvironment('API_URL');

String get apiUrl {
  if (_configuredUrl.isNotEmpty) return _configuredUrl;
  return defaultTargetPlatform == TargetPlatform.android ? 'http://10.0.2.2:5065' : 'http://localhost:5065';
}

class SecureTokenStore implements TokenStore {
  const SecureTokenStore();
  static const _storage = FlutterSecureStorage();

  @override
  Future<String?> read(String key) => _storage.read(key: key);

  @override
  Future<void> write(String key, String? value) =>
      value == null ? _storage.delete(key: key) : _storage.write(key: key, value: value);
}

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();
  final api = Api(baseUrl: apiUrl, tokens: const SecureTokenStore());
  await api.restore();
  runApp(PorsiyonApp(api: api));
}

class PorsiyonApp extends StatefulWidget {
  const PorsiyonApp({super.key, required this.api});
  final Api api;

  @override
  State<PorsiyonApp> createState() => _PorsiyonAppState();
}

class _PorsiyonAppState extends State<PorsiyonApp> {
  final _navigator = GlobalKey<NavigatorState>();
  late bool _signedIn = widget.api.signedIn;

  @override
  void initState() {
    super.initState();
    widget.api.onSignedOut = () {
      _navigator.currentState?.popUntil((r) => r.isFirst);
      if (mounted) setState(() => _signedIn = false);
    };
  }

  @override
  Widget build(BuildContext context) => ApiScope(
    api: widget.api,
    child: MaterialApp(
      navigatorKey: _navigator,
      title: 'Porsiyon',
      debugShowCheckedModeBanner: false,
      theme: buildTheme(),
      locale: const Locale('tr'),
      supportedLocales: const [Locale('tr')],
      localizationsDelegates: GlobalMaterialLocalizations.delegates,
      home: _signedIn ? const HomeShell() : AuthScreen(onSignedIn: () => setState(() => _signedIn = true)),
    ),
  );
}

class HomeShell extends StatefulWidget {
  const HomeShell({super.key});

  @override
  State<HomeShell> createState() => _HomeShellState();
}

class _HomeShellState extends State<HomeShell> {
  int _index = 0;

  static const _pages = [CookScreen(), RecipesScreen(), PlanScreen(), ProfileScreen()];

  @override
  Widget build(BuildContext context) => Scaffold(
    body: _pages[_index],
    bottomNavigationBar: NavigationBar(
      selectedIndex: _index,
      onDestinationSelected: (i) => setState(() => _index = i),
      destinations: const [
        NavigationDestination(icon: Icon(Icons.soup_kitchen_outlined), label: 'Ne pişirsem?'),
        NavigationDestination(icon: Icon(Icons.menu_book_outlined), label: 'Tarifler'),
        NavigationDestination(icon: Icon(Icons.calendar_month_outlined), label: 'Plan'),
        NavigationDestination(icon: Icon(Icons.person_outline), label: 'Profil'),
      ],
    ),
  );
}
