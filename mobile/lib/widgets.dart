import 'package:flutter/material.dart';

import 'api.dart';
import 'theme.dart';

class ApiScope extends InheritedWidget {
  const ApiScope({super.key, required this.api, required super.child});
  final Api api;

  static Api of(BuildContext context) => context.getInheritedWidgetOfExactType<ApiScope>()!.api;

  @override
  bool updateShouldNotify(ApiScope oldWidget) => api != oldWidget.api;
}

void showMessage(BuildContext context, Object message) => ScaffoldMessenger.of(context)
  ..hideCurrentSnackBar()
  ..showSnackBar(SnackBar(content: Text('$message')));

/// Yükleme, hata ve yenileme durumlarını tek yerde toplar.
class Loader<T> extends StatefulWidget {
  const Loader({super.key, required this.load, required this.builder});
  final Future<T> Function() load;
  final Widget Function(BuildContext context, T data, Future<void> Function() reload) builder;

  @override
  State<Loader<T>> createState() => _LoaderState<T>();
}

class _LoaderState<T> extends State<Loader<T>> {
  late Future<T> _future = widget.load();

  Future<void> _reload() async {
    final next = widget.load();
    setState(() {
      _future = next;
    });
    try {
      await next;
    } catch (_) {}
  }

  @override
  Widget build(BuildContext context) => FutureBuilder<T>(
    future: _future,
    builder: (context, snap) {
      if (snap.hasData) return widget.builder(context, snap.data as T, _reload);
      if (snap.hasError) {
        return Center(
          child: Padding(
            padding: const EdgeInsets.all(24),
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                Text('${snap.error}', textAlign: TextAlign.center),
                const SizedBox(height: 16),
                OutlinedButton(onPressed: _reload, child: const Text('Tekrar dene')),
              ],
            ),
          ),
        );
      }
      return const Center(child: CircularProgressIndicator());
    },
  );
}

class DishImage extends StatelessWidget {
  const DishImage(this.path, {super.key, this.radius = 6});
  final String? path;
  final double radius;

  @override
  Widget build(BuildContext context) {
    final url = ApiScope.of(context).image(path);
    return ClipRRect(
      borderRadius: BorderRadius.circular(radius),
      child: url == null
          ? const _Plate()
          : Image.network(
              url,
              fit: BoxFit.cover,
              width: double.infinity,
              height: double.infinity,
              excludeFromSemantics: true,
              errorBuilder: (_, _, _) => const _Plate(),
            ),
    );
  }
}

class _Plate extends StatelessWidget {
  const _Plate();

  @override
  Widget build(BuildContext context) => ColoredBox(
    color: Renk.celikAcik,
    child: Center(
      child: FractionallySizedBox(
        heightFactor: 0.8,
        child: AspectRatio(
          aspectRatio: 1,
          child: DecoratedBox(
            decoration: const BoxDecoration(
              shape: BoxShape.circle,
              color: Colors.white,
              boxShadow: [BoxShadow(color: Color(0x4D2A3438), blurRadius: 5, offset: Offset(0, 2))],
            ),
            child: Padding(
              padding: const EdgeInsets.all(8),
              child: DecoratedBox(
                decoration: BoxDecoration(
                  shape: BoxShape.circle,
                  border: Border.all(color: Renk.celikAcik, width: 2),
                ),
              ),
            ),
          ),
        ),
      ),
    ),
  );
}

/// Tabldot tepsisi: günün öğünleri tepsinin gözlerinde durur.
class Tray extends StatelessWidget {
  const Tray({super.key, required this.children});
  final List<Widget> children;

  @override
  Widget build(BuildContext context) => Container(
    padding: const EdgeInsets.all(10),
    decoration: BoxDecoration(
      borderRadius: BorderRadius.circular(22),
      border: Border.all(color: Renk.celikKoyu),
      gradient: const LinearGradient(
        begin: Alignment.topLeft,
        end: Alignment.bottomRight,
        colors: [Color(0xFFDFE5E7), Color(0xFFC3CCCF), Color(0xFFD6DDDF)],
      ),
    ),
    child: Column(
      children: [
        for (final (i, c) in children.indexed) ...[
          if (i > 0) const SizedBox(height: 8),
          Material(
            color: Renk.zemin,
            shape: RoundedRectangleBorder(
              borderRadius: BorderRadius.circular(13),
              side: const BorderSide(color: Color(0xFF9FAAAE)),
            ),
            clipBehavior: Clip.antiAlias,
            child: c,
          ),
        ],
      ],
    ),
  );
}

class Note extends StatelessWidget {
  const Note(this.text, {super.key, this.stop = false});
  final String text;
  final bool stop;

  @override
  Widget build(BuildContext context) => Container(
    width: double.infinity,
    padding: const EdgeInsets.all(14),
    decoration: BoxDecoration(
      color: stop ? Renk.uyari : Renk.hardalAcik,
      border: Border(left: BorderSide(color: stop ? Renk.bordo : Renk.hardal, width: 5)),
    ),
    child: Text(text),
  );
}

class BusyButton extends StatefulWidget {
  const BusyButton({super.key, required this.label, required this.onPressed});
  final String label;
  final Future<void> Function() onPressed;

  @override
  State<BusyButton> createState() => _BusyButtonState();
}

class _BusyButtonState extends State<BusyButton> {
  bool _busy = false;

  Future<void> _run() async {
    setState(() => _busy = true);
    try {
      await widget.onPressed();
    } catch (e) {
      if (mounted) showMessage(context, e);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) => FilledButton(
    onPressed: _busy ? null : _run,
    child: _busy
        ? SizedBox.square(
            dimension: 20,
            child: CircularProgressIndicator(strokeWidth: 2.5, semanticsLabel: '${widget.label}, bekleniyor'),
          )
        : Text(widget.label),
  );
}
