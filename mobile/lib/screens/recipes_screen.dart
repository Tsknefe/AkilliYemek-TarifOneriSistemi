import 'dart:async';

import 'package:flutter/material.dart';

import '../models.dart';
import '../widgets.dart';
import 'recipe_screen.dart';

class RecipesScreen extends StatefulWidget {
  const RecipesScreen({super.key});

  @override
  State<RecipesScreen> createState() => _RecipesScreenState();
}

class _RecipesScreenState extends State<RecipesScreen> {
  String _query = '';
  bool _favorites = false;
  Timer? _debounce;

  @override
  void dispose() {
    _debounce?.cancel();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final api = ApiScope.of(context);
    return Scaffold(
      appBar: AppBar(title: const Text('Tarifler')),
      body: Column(
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(18, 16, 18, 8),
            child: TextField(
              decoration: const InputDecoration(labelText: 'Tarif veya malzeme ara', prefixIcon: Icon(Icons.search)),
              onChanged: (v) {
                _debounce?.cancel();
                _debounce = Timer(const Duration(milliseconds: 350), () => setState(() => _query = v.trim()));
              },
            ),
          ),
          Align(
            alignment: Alignment.centerLeft,
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 18),
              child: Wrap(
                spacing: 8,
                children: [
                  ChoiceChip(
                    label: const Text('Hepsi'),
                    selected: !_favorites,
                    onSelected: (_) => setState(() => _favorites = false),
                  ),
                  ChoiceChip(
                    label: const Text('Favorilerim'),
                    selected: _favorites,
                    onSelected: (_) => setState(() => _favorites = true),
                  ),
                ],
              ),
            ),
          ),
          Expanded(
            child: Loader<List<RecipeCard>>(
              key: ValueKey('$_favorites$_query'),
              load: () async {
                if (!_favorites) return api.recipes(query: _query);
                final q = foldTr(_query);
                return (await api.favorites()).where((r) => foldTr(r.title).contains(q)).toList();
              },
              builder: (context, list, reload) => RefreshIndicator(
                onRefresh: reload,
                child: list.isEmpty
                    ? ListView(
                        padding: const EdgeInsets.all(18),
                        children: [
                          Text(
                            _favorites && _query.isEmpty
                                ? 'Henüz favorin yok. Tarif sayfasındaki kalp düğmesiyle ekleyebilirsin.'
                                : 'Bu aramaya uyan tarif yok.',
                          ),
                        ],
                      )
                    : ListView.separated(
                        padding: const EdgeInsets.fromLTRB(18, 8, 18, 24),
                        itemCount: list.length,
                        separatorBuilder: (_, _) => const Divider(),
                        itemBuilder: (context, i) => _RecipeRow(list[i], onClosed: _favorites ? reload : null),
                      ),
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _RecipeRow extends StatelessWidget {
  const _RecipeRow(this.recipe, {this.onClosed});
  final RecipeCard recipe;
  final Future<void> Function()? onClosed;

  @override
  Widget build(BuildContext context) {
    final text = Theme.of(context).textTheme;
    return InkWell(
      onTap: () async {
        await openRecipe(context, recipe.id);
        await onClosed?.call();
      },
      child: Padding(
        padding: const EdgeInsets.symmetric(vertical: 12),
        child: Row(
          children: [
            SizedBox(width: 104, height: 104, child: DishImage(recipe.imageUrl)),
            const SizedBox(width: 14),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(recipe.title, style: text.titleMedium),
                  const SizedBox(height: 4),
                  Text(recipe.facts, style: text.bodySmall),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }
}
