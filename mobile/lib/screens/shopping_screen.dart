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

  Future<void> _prices(ShoppingItem item, Future<void> Function() reload) async {
    final saved = await showModalBottomSheet<bool>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (_) => _PriceSheet(item: item),
    );
    if (saved ?? false) await reload();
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
                            onPressed: () => _prices(i, reload),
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

class _PriceSheet extends StatefulWidget {
  const _PriceSheet({required this.item});
  final ShoppingItem item;

  @override
  State<_PriceSheet> createState() => _PriceSheetState();
}

class _PriceSheetState extends State<_PriceSheet> {
  static const _units = {
    'tarti': 'kg fiyatı (tartıyla)',
    'g': 'gram, paket',
    'kg': 'kilogram, paket',
    'ml': 'mililitre, şişe',
    'l': 'litre, şişe',
    'adet': 'adet',
    'demet': 'demet',
  };

  final _price = TextEditingController();
  late final _amount = TextEditingController(text: formatNumber(widget.item.packAmount));
  late String _unit = widget.item.packUnit;
  String? _market;
  String? _error;
  bool _busy = false;
  Future<List<String>>? _markets;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    _markets ??= ApiScope.of(context).markets();
  }

  @override
  void dispose() {
    _price.dispose();
    _amount.dispose();
    super.dispose();
  }

  double _number(TextEditingController c) => double.tryParse(c.text.trim().replaceAll(',', '.')) ?? 0;

  Future<void> _save() async {
    if (_market == null || _number(_price) <= 0) {
      setState(() => _error = 'Marketi seç ve fiyatı yaz.');
      return;
    }
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await ApiScope.of(context).addPrice(
        ingredientId: widget.item.ingredientId,
        market: _market!,
        price: _number(_price),
        amount: _number(_amount),
        unit: _unit,
      );
      if (mounted) Navigator.pop(context, true);
    } on ApiException catch (e) {
      if (mounted) {
        setState(() {
          _busy = false;
          _error = e.message;
        });
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final offers = widget.item.offers;
    final top = offers.isEmpty ? 1.0 : offers.last.cost;
    return SingleChildScrollView(
      padding: EdgeInsets.fromLTRB(20, 0, 20, 24 + MediaQuery.viewInsetsOf(context).bottom),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text('${widget.item.name} fiyatı', style: Theme.of(context).textTheme.titleLarge),
          const SizedBox(height: 4),
          Text(offers.isEmpty ? 'Henüz fiyat girilmemiş.' : '${widget.item.amount} için kasada ödeyeceğin tutar'),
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
          FutureBuilder<List<String>>(
            future: _markets,
            builder: (_, s) => DropdownButtonFormField<String>(
              initialValue: _market,
              decoration: InputDecoration(labelText: 'Market', errorText: s.hasError ? 'Marketler alınamadı.' : null),
              items: [for (final m in s.data ?? const <String>[]) DropdownMenuItem(value: m, child: Text(m))],
              onChanged: (v) => setState(() => _market = v),
            ),
          ),
          const SizedBox(height: 12),
          TextField(
            controller: _price,
            keyboardType: const TextInputType.numberWithOptions(decimal: true),
            decoration: const InputDecoration(labelText: 'Fiyat (₺)'),
          ),
          const SizedBox(height: 12),
          DropdownButtonFormField<String>(
            initialValue: _unit,
            decoration: const InputDecoration(labelText: 'Satış şekli'),
            items: [for (final u in _units.entries) DropdownMenuItem(value: u.key, child: Text(u.value))],
            onChanged: (v) => setState(() => _unit = v ?? _unit),
          ),
          if (_unit != 'tarti') ...[
            const SizedBox(height: 12),
            TextField(
              controller: _amount,
              keyboardType: const TextInputType.numberWithOptions(decimal: true),
              decoration: const InputDecoration(labelText: 'Paketteki miktar'),
            ),
          ],
          if (_error != null) ...[
            const SizedBox(height: 12),
            Text(_error!, style: TextStyle(color: Theme.of(context).colorScheme.error, fontWeight: FontWeight.w700)),
          ],
          const SizedBox(height: 16),
          FilledButton(onPressed: _busy ? null : _save, child: Text(_busy ? 'Kaydediliyor' : 'Fiyatı kaydet')),
        ],
      ),
    );
  }
}
