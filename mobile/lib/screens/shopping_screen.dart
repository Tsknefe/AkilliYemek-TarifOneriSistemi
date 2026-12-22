import 'package:flutter/material.dart';

import '../models.dart';
import '../theme.dart';
import '../widgets.dart';

class ShoppingScreen extends StatefulWidget {
  const ShoppingScreen({super.key, required this.planId});
  final int planId;

  @override
  State<ShoppingScreen> createState() => _ShoppingScreenState();
}

class _ShoppingScreenState extends State<ShoppingScreen> {
  final Set<int> _done = {};

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    ApiScope.of(context).tokens.read('alisveris-${widget.planId}').then((v) {
      if (mounted && v != null) {
        setState(() => _done.addAll(v.split(',').map(int.tryParse).whereType<int>()));
      }
    });
  }

  void _toggle(int id, bool on) {
    setState(() => on ? _done.add(id) : _done.remove(id));
    ApiScope.of(context).tokens.write('alisveris-${widget.planId}', _done.isEmpty ? null : _done.join(','));
  }

  @override
  Widget build(BuildContext context) {
    final api = ApiScope.of(context);
    final text = Theme.of(context).textTheme;
    return Scaffold(
      appBar: AppBar(title: const Text('Alışveriş listesi')),
      body: Loader<List<ShoppingItem>>(
        load: () => api.shopping(widget.planId),
        builder: (context, items, reload) {
          final aisles = <String, List<ShoppingItem>>{};
          for (final i in items) {
            aisles.putIfAbsent(i.aisle, () => []).add(i);
          }
          return RefreshIndicator(
            onRefresh: reload,
            child: ListView(
              padding: const EdgeInsets.fromLTRB(18, 12, 18, 36),
              children: [
                if (items.isEmpty) const Text('Planda henüz tarif yok.'),
                for (final a in aisles.entries) ...[
                  Padding(
                    padding: const EdgeInsets.only(top: 18, bottom: 4),
                    child: Text(a.key, style: text.titleLarge),
                  ),
                  for (final i in a.value) ...[
                    CheckboxListTile(
                      contentPadding: EdgeInsets.zero,
                      controlAffinity: ListTileControlAffinity.leading,
                      activeColor: Renk.tursu,
                      value: _done.contains(i.ingredientId),
                      onChanged: (v) => _toggle(i.ingredientId, v ?? false),
                      title: Text(
                        i.name,
                        style: _done.contains(i.ingredientId)
                            ? const TextStyle(decoration: TextDecoration.lineThrough, color: Renk.soluk)
                            : null,
                      ),
                      secondary: Text(i.amount, style: const TextStyle(fontWeight: FontWeight.w700, fontSize: 15)),
                    ),
                    const Divider(),
                  ],
                ],
              ],
            ),
          );
        },
      ),
    );
  }
}
