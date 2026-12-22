import 'package:flutter/material.dart';

import '../api.dart';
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

  void _prices(ShoppingItem item) => showModalBottomSheet<void>(
    context: context,
    isScrollControlled: true,
    showDragHandle: true,
    builder: (_) => _PriceSheet(item: item),
  );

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
                if (items.isNotEmpty) ...[
                  Text('${items.where((i) => _done.contains(i.ingredientId)).length} / ${items.length} alındı', style: text.titleMedium),
                  const SizedBox(height: 8),
                  TweenAnimationBuilder<double>(
                    tween: Tween(end: items.where((i) => _done.contains(i.ingredientId)).length / items.length),
                    duration: const Duration(milliseconds: 400),
                    builder: (_, v, _) => ClipRRect(
                      borderRadius: BorderRadius.circular(9),
                      child: LinearProgressIndicator(value: v, minHeight: 9, color: Renk.tursu),
                    ),
                  ),
                ],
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
                      subtitle: i.bestPrice == null
                          ? null
                          : Text(i.bestPrice!, style: const TextStyle(color: Renk.tursu, fontWeight: FontWeight.w700)),
                      secondary: Row(
                        mainAxisSize: MainAxisSize.min,
                        children: [
                          Text(i.amount, style: const TextStyle(fontWeight: FontWeight.w700, fontSize: 15)),
                          IconButton(
                            tooltip: '${i.name} fiyatları',
                            icon: const Icon(Icons.storefront_outlined),
                            onPressed: () => _prices(i),
                          ),
                        ],
                      ),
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

class _PriceSheet extends StatelessWidget {
  const _PriceSheet({required this.item});
  final ShoppingItem item;

  @override
  Widget build(BuildContext context) {
    final offers = item.offers;
    final top = offers.isEmpty ? 1.0 : offers.last.cost;
    return SingleChildScrollView(
      padding: const EdgeInsets.fromLTRB(20, 0, 20, 24),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text('${item.name} fiyatı', style: Theme.of(context).textTheme.titleLarge),
          const SizedBox(height: 4),
          Text(offers.isEmpty ? 'Bu malzeme için şu an market fiyatı yok.' : '${item.amount} için kasada ödeyeceğin tutar'),
          const SizedBox(height: 12),
          for (final (n, o) in offers.indexed) ...[
            Row(
              children: [
                Expanded(child: Text(o.market, style: const TextStyle(fontWeight: FontWeight.w700))),
                Text('${o.cost.toStringAsFixed(2).replaceAll('.', ',')} ₺', style: const TextStyle(fontWeight: FontWeight.w700)),
              ],
            ),
            const SizedBox(height: 4),
            LinearProgressIndicator(
              value: top <= 0 ? 0 : o.cost / top,
              minHeight: 8,
              borderRadius: BorderRadius.circular(9),
              color: n == 0 ? Renk.tursu : Renk.soluk,
            ),
            const SizedBox(height: 12),
          ],
          if (offers.isNotEmpty) const Text('Raftaki fiyat şubeye göre değişebilir.', style: TextStyle(color: Renk.soluk)),
        ],
      ),
    );
  }
}
