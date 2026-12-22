import 'package:flutter/material.dart';

import '../models.dart';
import '../widgets.dart';

class IngredientPicker extends StatefulWidget {
  const IngredientPicker({super.key, required this.title, required this.selected});
  final String title;
  final Map<int, String> selected;

  @override
  State<IngredientPicker> createState() => _IngredientPickerState();
}

class _IngredientPickerState extends State<IngredientPicker> {
  late final Map<int, String> _selected = {...widget.selected};
  String _query = '';

  @override
  Widget build(BuildContext context) {
    final api = ApiScope.of(context);
    return Scaffold(
      appBar: AppBar(title: Text(widget.title)),
      body: Loader<List<Ingredient>>(
        load: api.ingredients,
        builder: (context, all, _) {
          final q = foldTr(_query.trim());
          final groups = <String, List<Ingredient>>{};
          for (final i in all.where((i) => q.isEmpty || foldTr(i.name).contains(q))) {
            groups.putIfAbsent(i.aisle, () => []).add(i);
          }
          return ListView(
            padding: const EdgeInsets.all(18),
            children: [
              TextField(
                decoration: const InputDecoration(labelText: 'Malzeme ara', prefixIcon: Icon(Icons.search)),
                onChanged: (v) => setState(() => _query = v),
              ),
              if (groups.isEmpty)
                const Padding(padding: EdgeInsets.only(top: 20), child: Text('Bu adla bir malzeme yok.')),
              for (final g in groups.entries) ...[
                const SizedBox(height: 18),
                Text(g.key, style: Theme.of(context).textTheme.titleMedium),
                const SizedBox(height: 6),
                Wrap(
                  spacing: 8,
                  runSpacing: 4,
                  children: [
                    for (final i in g.value)
                      FilterChip(
                        label: Text(i.name),
                        selected: _selected.containsKey(i.id),
                        labelStyle: TextStyle(
                          fontFamily: 'SofiaSans',
                          color: _selected.containsKey(i.id) ? Colors.white : null,
                        ),
                        onSelected: (on) => setState(() => on ? _selected[i.id] = i.name : _selected.remove(i.id)),
                      ),
                  ],
                ),
              ],
            ],
          );
        },
      ),
      bottomNavigationBar: SafeArea(
        child: Padding(
          padding: const EdgeInsets.fromLTRB(18, 8, 18, 12),
          child: FilledButton(
            onPressed: () => Navigator.of(context).pop(_selected),
            child: Text(_selected.isEmpty ? 'Seçimi kaydet' : '${_selected.length} malzemeyi kaydet'),
          ),
        ),
      ),
    );
  }
}
