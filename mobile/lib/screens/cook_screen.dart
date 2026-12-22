import 'package:flutter/material.dart';

import '../models.dart';
import '../theme.dart';
import '../widgets.dart';
import 'ingredient_picker.dart';
import 'recipe_screen.dart';

const mealOptions = {'breakfast': 'Kahvaltı', 'lunch': 'Öğle', 'dinner': 'Akşam', 'snack': 'Ara Öğün'};

class CookScreen extends StatefulWidget {
  const CookScreen({super.key});

  @override
  State<CookScreen> createState() => _CookScreenState();
}

class _CookScreenState extends State<CookScreen> {
  final _text = TextEditingController();
  Map<int, String> _have = {};
  Map<int, String> _exclude = {};
  int? _minutes;
  double? _calories;
  String? _meal;
  String? _diet;
  Future<RecommendationSet>? _results;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    _results ??= _query();
  }

  @override
  void dispose() {
    _text.dispose();
    super.dispose();
  }

  Future<RecommendationSet> _query() => ApiScope.of(context).recommend(
    ingredientIds: _have.keys.toList(),
    excludeIds: _exclude.keys.toList(),
    maxMinutes: _minutes,
    calories: _calories,
    meal: _meal,
    diet: _diet,
  );

  void _refresh() {
    final next = _query();
    setState(() {
      _results = next;
    });
  }

  Future<void> _ask() async {
    final text = _text.text.trim();
    if (text.isEmpty) return;
    FocusScope.of(context).unfocus();
    final r = await ApiScope.of(context).assistant(text);
    if (!mounted) return;
    _have = {for (final i in r.ingredients) i.id: i.name};
    _exclude = {for (final i in r.excluded) i.id: i.name};
    _minutes = r.maxMinutes;
    _calories = r.calories;
    _diet = r.diet;
    _meal = mealOptions.entries.where((e) => e.value == r.meal).map((e) => e.key).firstOrNull;
    _refresh();
    if (r.unknown.isNotEmpty) showMessage(context, 'Listede bulunamadı: ${r.unknown.join(', ')}');
  }

  Future<void> _pick() async {
    final picked = await Navigator.of(context).push<Map<int, String>>(
      MaterialPageRoute(
        builder: (_) => IngredientPicker(title: 'Elindeki malzemeler', selected: _have),
      ),
    );
    if (picked == null || !mounted) return;
    _have = picked;
    _refresh();
  }

  @override
  Widget build(BuildContext context) {
    final text = Theme.of(context).textTheme;
    return SafeArea(
      child: ListView(
        padding: const EdgeInsets.fromLTRB(18, 20, 18, 32),
        children: [
          Text('Evde ne varsa ondan pişir.', style: text.headlineLarge),
          const SizedBox(height: 14),
          TextField(
            controller: _text,
            maxLength: 500,
            minLines: 2,
            maxLines: 4,
            decoration: const InputDecoration(
              labelText: 'Elindekiler ve isteğin',
              hintText: 'Domates, yumurta var. 20 dakikam var, mantar olmasın.',
              alignLabelWithHint: true,
              counterText: '',
            ),
          ),
          const SizedBox(height: 10),
          Row(
            children: [
              BusyButton(label: 'Tarif bul', onPressed: _ask),
              const SizedBox(width: 10),
              Expanded(
                child: OutlinedButton(onPressed: _pick, child: const Text('Listeden seç')),
              ),
            ],
          ),
          const SizedBox(height: 14),
          Wrap(
            spacing: 8,
            runSpacing: 4,
            children: [
              for (final e in mealOptions.entries)
                ChoiceChip(
                  label: Text(e.value),
                  selected: _meal == e.key,
                  onSelected: (on) {
                    _meal = on ? e.key : null;
                    _refresh();
                  },
                ),
              for (final m in const [20, 40])
                ChoiceChip(
                  label: Text('En fazla $m dk'),
                  selected: _minutes == m,
                  onSelected: (on) {
                    _minutes = on ? m : null;
                    _refresh();
                  },
                ),
              for (final e in _have.entries)
                InputChip(
                  label: Text(e.value),
                  onDeleted: () {
                    _have.remove(e.key);
                    _refresh();
                  },
                ),
              for (final e in _exclude.entries)
                InputChip(
                  label: Text('${e.value} hariç'),
                  onDeleted: () {
                    _exclude.remove(e.key);
                    _refresh();
                  },
                ),
            ],
          ),
          const SizedBox(height: 22),
          FutureBuilder<RecommendationSet>(
            future: _results,
            builder: (context, snap) {
              if (snap.connectionState != ConnectionState.done) {
                return const Padding(
                  padding: EdgeInsets.all(40),
                  child: Center(child: CircularProgressIndicator()),
                );
              }
              if (snap.hasError) {
                return Column(
                  children: [
                    Text('${snap.error}'),
                    const SizedBox(height: 12),
                    OutlinedButton(onPressed: _refresh, child: const Text('Tekrar dene')),
                  ],
                );
              }
              final set = snap.data!;
              return Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(set.items.isEmpty ? 'Uygun tarif bulunamadı' : 'Sana uygun tarifler', style: text.titleLarge),
                  if (set.items.isEmpty)
                    const Padding(
                      padding: EdgeInsets.only(top: 6),
                      child: Text('Birkaç malzeme daha seç, süreyi artır ya da öğün seçimini kaldır.'),
                    ),
                  if (set.excluded > 0)
                    Padding(
                      padding: const EdgeInsets.only(top: 6),
                      child: Text(
                        '${set.excluded} tarif, beslenme tercihine veya alerjine uymadığı ya da doğrulanamadığı için elendi.',
                        style: text.bodySmall,
                      ),
                    ),
                  const SizedBox(height: 14),
                  for (final r in set.items) _ResultTile(r),
                ],
              );
            },
          ),
        ],
      ),
    );
  }
}

class _ResultTile extends StatelessWidget {
  const _ResultTile(this.item);
  final Recommendation item;

  @override
  Widget build(BuildContext context) {
    final text = Theme.of(context).textTheme;
    return InkWell(
      onTap: () => openRecipe(context, item.recipe.id),
      child: Padding(
        padding: const EdgeInsets.only(bottom: 22),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            AspectRatio(aspectRatio: 1.25, child: DishImage(item.recipe.imageUrl)),
            const SizedBox(height: 10),
            Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Expanded(child: Text(item.recipe.title, style: text.titleLarge)),
                const SizedBox(width: 12),
                Text('%${item.percent} uygun', style: text.titleMedium?.copyWith(color: Renk.tursu)),
              ],
            ),
            const SizedBox(height: 4),
            for (final r in item.reasons.take(3)) Text(r),
            if (item.missing.isNotEmpty)
              Text(
                'Eksik: ${item.missing.take(4).join(', ')}'
                '${item.missing.length > 4 ? ' ve ${item.missing.length - 4} malzeme' : ''}',
                style: text.bodySmall,
              ),
          ],
        ),
      ),
    );
  }
}
