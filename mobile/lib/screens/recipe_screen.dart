import 'package:flutter/material.dart';

import '../models.dart';
import '../theme.dart';
import '../widgets.dart';

Future<void> openRecipe(BuildContext context, int id) =>
    Navigator.of(context).push<void>(MaterialPageRoute(builder: (_) => RecipeScreen(id: id)));

class RecipeScreen extends StatelessWidget {
  const RecipeScreen({super.key, required this.id});
  final int id;

  @override
  Widget build(BuildContext context) {
    final api = ApiScope.of(context);
    return Loader<RecipeDetail>(
      load: () => api.recipe(id),
      builder: (context, d, reload) {
        final text = Theme.of(context).textTheme;

        Future<void> act(Future<void> Function() action) async {
          try {
            await action();
            await reload();
          } catch (e) {
            if (context.mounted) showMessage(context, e);
          }
        }

        return Scaffold(
          appBar: AppBar(
            title: Text(d.recipe.title),
            actions: [
              IconButton(
                tooltip: d.isFavorite ? 'Favorilerden çıkar' : 'Favorilere ekle',
                icon: Icon(d.isFavorite ? Icons.favorite : Icons.favorite_border, color: Renk.bordo),
                onPressed: () => act(() => api.setFavorite(id, !d.isFavorite)),
              ),
            ],
          ),
          body: ListView(
            padding: const EdgeInsets.fromLTRB(18, 18, 18, 36),
            children: [
              AspectRatio(aspectRatio: 1, child: DishImage(d.recipe.imageUrl, radius: 28)),
              const SizedBox(height: 14),
              if (d.recipe.description != null) Text(d.recipe.description!, style: text.bodyLarge),
              const SizedBox(height: 6),
              Text('${d.recipe.facts}   ${d.recipe.servings} porsiyon', style: text.bodySmall),
              Row(
                children: [
                  for (var s = 1; s <= 5; s++)
                    IconButton(
                      padding: EdgeInsets.zero,
                      tooltip: '$s yıldız ver',
                      icon: Icon(
                        (d.myRating ?? 0) >= s ? Icons.star : Icons.star_border,
                        color: const Color(0xFFC98A00),
                      ),
                      onPressed: () => act(() => api.rate(id, s)),
                    ),
                ],
              ),
              if (d.warning != null) Note('Sana uygun görünmüyor. ${d.warning}.', stop: true),
              const SizedBox(height: 22),
              Text('Malzemeler', style: text.titleLarge),
              const SizedBox(height: 6),
              if (d.ingredients.isEmpty) const Text('Malzeme listesi henüz girilmemiş.'),
              for (final i in d.ingredients) ...[
                Row(
                  children: [
                    Expanded(child: Text(i.name)),
                    TextButton(
                      onPressed: () => _showSubstitutes(context, i),
                      child: Text('Yerine?', semanticsLabel: '${i.name} yerine ne kullanılır'),
                    ),
                    Text(i.text),
                  ],
                ),
                const Divider(),
              ],
              const SizedBox(height: 14),
              Note(
                [
                  if (d.allergens.isNotEmpty)
                    'Alerjenler: ${d.allergens.join(', ')}.'
                  else if (d.allergensComplete)
                    'Listelenen malzemelerde bilinen bir alerjen yok.',
                  if (!d.allergensComplete) 'Bazı malzemeler sınıflandırılmadığı için alerjen listesi eksik olabilir.',
                  'Paketli ürünlerde etiketi de kontrol et.',
                ].join(' '),
              ),
              const SizedBox(height: 26),
              Text('Hazırlanışı', style: text.titleLarge),
              const SizedBox(height: 10),
              if (d.steps.isEmpty) const Text('Hazırlanış adımları henüz girilmemiş.'),
              for (final (i, s) in d.steps.indexed)
                Padding(
                  padding: const EdgeInsets.only(bottom: 14),
                  child: Row(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      SizedBox(
                        width: 34,
                        child: Text('${i + 1}', style: text.titleLarge?.copyWith(color: Renk.bordo)),
                      ),
                      Expanded(child: _Step(s)),
                    ],
                  ),
                ),
              if (d.tips.isNotEmpty)
                Container(
                  padding: const EdgeInsets.all(16),
                  decoration: BoxDecoration(color: Renk.hardalAcik, borderRadius: BorderRadius.circular(18)),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text('Püf noktaları', style: text.titleMedium),
                      for (final t in d.tips) Padding(padding: const EdgeInsets.only(top: 8), child: Text(t, style: text.bodyLarge)),
                    ],
                  ),
                ),
              if (d.nutrition case final n?) ...[
                const SizedBox(height: 14),
                Text('Bir porsiyonda', style: text.titleLarge),
                const SizedBox(height: 8),
                Row(
                  children: [
                    _Fact('${n.calories}', 'kcal'),
                    _Fact('${formatNumber(n.protein)} g', 'Protein'),
                    _Fact('${formatNumber(n.fat)} g', 'Yağ'),
                    _Fact('${formatNumber(n.carbs)} g', 'Karb.'),
                  ],
                ),
                const SizedBox(height: 6),
                Text(
                  n.reliable
                      ? 'Malzeme listesinden hesaplanan yaklaşık değerler.'
                      : 'Bazı malzemelerin değeri bilinmiyor, gerçek değerler farklı olabilir.',
                  style: text.bodySmall,
                ),
              ],
            ],
          ),
        );
      },
    );
  }

  void _showSubstitutes(BuildContext context, RecipeIngredient ingredient) {
    final api = ApiScope.of(context);
    showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      builder: (context) => ConstrainedBox(
        constraints: BoxConstraints(maxHeight: MediaQuery.sizeOf(context).height * 0.7, minHeight: 200),
        child: Loader<SubstituteResult>(
          load: () => api.substitutes(id, ingredient.ingredientId),
          builder: (context, r, _) {
            final text = Theme.of(context).textTheme;
            return ListView(
              shrinkWrap: true,
              padding: const EdgeInsets.fromLTRB(20, 0, 20, 28),
              children: [
                Text('${ingredient.name} yerine', style: text.titleLarge),
                const SizedBox(height: 10),
                if (r.items.isEmpty) const Text('Uygun bir seçenek bulunamadı.'),
                for (final s in r.items) ...[
                  Text(s.name, style: text.titleMedium),
                  Text('${s.amount}. ${s.note}'),
                  const SizedBox(height: 12),
                ],
                if (r.rejected > 0)
                  Text(
                    '${r.rejected} seçenek beslenme tercihine veya alerjine uymadığı ya da doğrulanamadığı için gösterilmedi.',
                    style: text.bodySmall,
                  ),
                if (r.usedAi) Text('Seçenekler yapay zekâ ile üretildi, hata içerebilir.', style: text.bodySmall),
              ],
            );
          },
        ),
      ),
    );
  }
}

class _Fact extends StatelessWidget {
  const _Fact(this.value, this.label);
  final String value;
  final String label;

  @override
  Widget build(BuildContext context) => Expanded(
    child: Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(value, style: Theme.of(context).textTheme.titleMedium),
        Text(label, style: Theme.of(context).textTheme.bodySmall),
      ],
    ),
  );
}

/// "Soğanı kavur: Orta ateşte..." satırını kalın başlık ve açıklama olarak yazar.
class _Step extends StatelessWidget {
  const _Step(this.step);
  final String step;

  @override
  Widget build(BuildContext context) {
    final text = Theme.of(context).textTheme;
    final at = step.indexOf(': ');
    if (at < 3 || at > 45) return Text(step, style: text.bodyLarge);
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Text(step.substring(0, at), style: text.titleMedium),
        const SizedBox(height: 2),
        Text(step.substring(at + 2), style: text.bodyLarge),
      ],
    );
  }
}
