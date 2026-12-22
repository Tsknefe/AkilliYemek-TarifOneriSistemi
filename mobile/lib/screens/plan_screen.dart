import 'package:flutter/material.dart';

import '../models.dart';
import '../theme.dart';
import '../widgets.dart';
import 'recipe_screen.dart';
import 'shopping_screen.dart';

class PlanScreen extends StatelessWidget {
  const PlanScreen({super.key});

  @override
  Widget build(BuildContext context) {
    final api = ApiScope.of(context);
    return Loader<Plan?>(
      load: () async {
        final plans = await api.plans();
        if (plans.isEmpty) return null;
        final today = DateUtils.dateOnly(DateTime.now());
        final current = plans.where(
          (p) => !p.startDate.isAfter(today) && today.difference(DateUtils.dateOnly(p.startDate)).inDays < 7,
        );
        return api.plan((current.firstOrNull ?? plans.first).id);
      },
      builder: (context, plan, reload) => _PlanView(plan: plan, reload: reload),
    );
  }
}

class _PlanView extends StatefulWidget {
  const _PlanView({required this.plan, required this.reload});
  final Plan? plan;
  final Future<void> Function() reload;

  @override
  State<_PlanView> createState() => _PlanViewState();
}

class _PlanViewState extends State<_PlanView> {
  late Plan? _plan = widget.plan;
  int? _swapping;

  @override
  void didUpdateWidget(_PlanView old) {
    super.didUpdateWidget(old);
    if (old.plan != widget.plan) _plan = widget.plan;
  }

  Future<void> _create() async {
    final created = await showModalBottomSheet<Plan>(
      context: context,
      showDragHandle: true,
      isScrollControlled: true,
      builder: (_) => _NewPlanSheet(old: _plan),
    );
    if (created != null && mounted) setState(() => _plan = created);
  }

  Future<void> _swap(int itemId) async {
    setState(() => _swapping = itemId);
    try {
      final next = await ApiScope.of(context).swapMeal(itemId);
      if (mounted) setState(() => _plan = next);
    } catch (e) {
      if (mounted) showMessage(context, e);
    } finally {
      if (mounted) setState(() => _swapping = null);
    }
  }

  @override
  Widget build(BuildContext context) {
    final text = Theme.of(context).textTheme;
    final plan = _plan;
    return Scaffold(
      appBar: AppBar(title: const Text('Haftalık plan')),
      body: plan == null
          ? ListView(
              padding: const EdgeInsets.all(18),
              children: [
                Text('Haftanın yemeği tek seferde hazır', style: text.headlineMedium),
                const SizedBox(height: 10),
                const Text('Kalori hedefine ve alerjilerine uyan 7 günlük bir plan ve alışveriş listesi oluştur.'),
                const SizedBox(height: 20),
                FilledButton(onPressed: _create, child: const Text('Plan oluştur')),
              ],
            )
          : RefreshIndicator(
              onRefresh: widget.reload,
              child: ListView(
                padding: const EdgeInsets.fromLTRB(18, 18, 18, 36),
                children: [
                  Text('${dayMonth(plan.startDate)} haftası, ${plan.persons} kişi', style: text.bodySmall),
                  const SizedBox(height: 10),
                  Row(
                    children: [
                      Expanded(
                        child: FilledButton(
                          onPressed: () =>
                              Navigator.of(context)
                                  .push<void>(MaterialPageRoute(builder: (_) => ShoppingScreen(planId: plan.id))),
                          child: const Text('Alışveriş listesi'),
                        ),
                      ),
                      const SizedBox(width: 10),
                      Expanded(
                        child: OutlinedButton(onPressed: _create, child: const Text('Yeni plan')),
                      ),
                    ],
                  ),
                  for (final day in plan.days) ...[
                    const SizedBox(height: 26),
                    Row(
                      crossAxisAlignment: CrossAxisAlignment.end,
                      children: [
                        Text(dayName(day.date), style: text.titleLarge),
                        const SizedBox(width: 8),
                        Expanded(child: Text(dayMonth(day.date), style: text.bodySmall)),
                        Text('${day.calories} / ${plan.targetCalories} kcal', style: text.bodySmall),
                      ],
                    ),
                    const SizedBox(height: 8),
                    Tray(children: [for (final m in day.meals) _meal(context, m)]),
                  ],
                ],
              ),
            ),
    );
  }

  Widget _meal(BuildContext context, PlanMeal m) {
    final text = Theme.of(context).textTheme;
    return InkWell(
      onTap: () => openRecipe(context, m.recipeId),
      child: Padding(
        padding: const EdgeInsets.all(6),
        child: Row(
          children: [
            SizedBox(width: 92, height: 92, child: DishImage(m.imageUrl, radius: 18)),
            const SizedBox(width: 12),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(m.meal, style: text.bodySmall),
                  Text(m.title, style: text.titleMedium),
                  Text(m.facts, style: text.bodySmall),
                ],
              ),
            ),
            _swapping == m.itemId
                ? const Padding(
                    padding: EdgeInsets.all(14),
                    child: SizedBox.square(dimension: 20, child: CircularProgressIndicator(strokeWidth: 2.5)),
                  )
                : IconButton(
                    tooltip: '${m.title} yerine başka tarif getir',
                    color: Renk.bordo,
                    icon: const Icon(Icons.autorenew),
                    onPressed: _swapping == null ? () => _swap(m.itemId) : null,
                  ),
          ],
        ),
      ),
    );
  }
}

class _NewPlanSheet extends StatefulWidget {
  const _NewPlanSheet({this.old});
  final Plan? old;

  @override
  State<_NewPlanSheet> createState() => _NewPlanSheetState();
}

class _NewPlanSheetState extends State<_NewPlanSheet> {
  DateTime _start = DateUtils.dateOnly(DateTime.now());
  late int _persons = widget.old?.persons ?? 1;
  bool _snack = false;

  bool get _replaces => widget.old != null && DateUtils.isSameDay(widget.old!.startDate, _start);

  @override
  Widget build(BuildContext context) {
    final text = Theme.of(context).textTheme;
    return SafeArea(
      child: Padding(
        padding: const EdgeInsets.fromLTRB(20, 0, 20, 20),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text('Yeni plan', style: text.titleLarge),
            ListTile(
              contentPadding: EdgeInsets.zero,
              title: const Text('Başlangıç'),
              trailing: Text('${dayMonth(_start)} ${dayName(_start)}'),
              onTap: () async {
                final now = DateUtils.dateOnly(DateTime.now());
                final d = await showDatePicker(
                  context: context,
                  initialDate: _start,
                  firstDate: now,
                  lastDate: now.add(const Duration(days: 60)),
                );
                if (d != null) setState(() => _start = d);
              },
            ),
            ListTile(
              contentPadding: EdgeInsets.zero,
              title: const Text('Kaç kişi'),
              trailing: Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  IconButton(
                    tooltip: 'Azalt',
                    onPressed: _persons > 1 ? () => setState(() => _persons--) : null,
                    icon: const Icon(Icons.remove),
                  ),
                  Text('$_persons', style: text.titleMedium),
                  IconButton(
                    tooltip: 'Artır',
                    onPressed: _persons < 12 ? () => setState(() => _persons++) : null,
                    icon: const Icon(Icons.add),
                  ),
                ],
              ),
            ),
            SwitchListTile(
              contentPadding: EdgeInsets.zero,
              title: const Text('Ara öğün ekle'),
              value: _snack,
              onChanged: (v) => setState(() => _snack = v),
            ),
            if (_replaces) const Note('Bu tarihte başlayan planın yerine geçer.'),
            const SizedBox(height: 14),
            BusyButton(
              label: 'Plan oluştur',
              onPressed: () async {
                final plan = await ApiScope.of(context).createPlan(start: _start, persons: _persons, withSnack: _snack);
                if (context.mounted) Navigator.of(context).pop(plan);
              },
            ),
          ],
        ),
      ),
    );
  }
}
