import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

import '../models.dart';
import '../widgets.dart';
import 'ingredient_picker.dart';

typedef _Data = ({ProfileInfo info, List<Option> diets, List<Option> allergens});

class ProfileScreen extends StatelessWidget {
  const ProfileScreen({super.key});

  @override
  Widget build(BuildContext context) {
    final api = ApiScope.of(context);
    return Scaffold(
      appBar: AppBar(
        title: const Text('Profil'),
        actions: [TextButton(onPressed: api.signOut, child: const Text('Çıkış yap'))],
      ),
      body: Loader<_Data>(
        load: () async {
          final options = await api.profileOptions();
          return (info: await api.profile(), diets: options.diets, allergens: options.allergens);
        },
        builder: (context, data, reload) => _ProfileForm(data: data, reload: reload),
      ),
    );
  }
}

class _ProfileForm extends StatefulWidget {
  const _ProfileForm({required this.data, required this.reload});
  final _Data data;
  final Future<void> Function() reload;

  @override
  State<_ProfileForm> createState() => _ProfileFormState();
}

class _ProfileFormState extends State<_ProfileForm> {
  final _form = GlobalKey<FormState>();
  late final Profile _p = widget.data.info.profile;
  late int _target = widget.data.info.target;
  late String? _note = widget.data.info.note;

  Future<void> _save() async {
    if (!_form.currentState!.validate()) return;
    _form.currentState!.save();
    final saved = await ApiScope.of(context).saveProfile(_p);
    if (!mounted) return;
    setState(() {
      _target = saved.target;
      _note = saved.note;
    });
    showMessage(context, 'Profilin kaydedildi.');
  }

  Future<void> _editFood(String kind, String title, List<Ingredient> current) async {
    final api = ApiScope.of(context);
    final before = {for (final i in current) i.id: i.name};
    final after = await Navigator.of(context).push<Map<int, String>>(
      MaterialPageRoute(
        builder: (_) => IngredientPicker(title: title, selected: before),
      ),
    );
    if (after == null) return;
    try {
      for (final id in after.keys.where((id) => !before.containsKey(id))) {
        await api.setFood(kind, id, true);
      }
      for (final id in before.keys.where((id) => !after.containsKey(id))) {
        await api.setFood(kind, id, false);
      }
    } catch (e) {
      if (mounted) showMessage(context, e);
    }
    await widget.reload();
  }

  Widget _number(String label, double value, double min, double max, void Function(double) save) => TextFormField(
    initialValue: formatNumber(value),
    decoration: InputDecoration(labelText: label),
    keyboardType: const TextInputType.numberWithOptions(decimal: true),
    inputFormatters: [FilteringTextInputFormatter.allow(RegExp('[0-9.,]'))],
    validator: (v) {
      final n = parseNumber(v ?? '');
      return n == null || n < min || n > max ? '${min.toInt()}-${max.toInt()} arası' : null;
    },
    onSaved: (v) => save(parseNumber(v!)!),
  );

  Widget _choice(String label, String value, Map<String, String> options, void Function(String) save) =>
      DropdownButtonFormField<String>(
        initialValue: options.containsKey(value) ? value : options.keys.first,
        isExpanded: true,
        decoration: InputDecoration(labelText: label),
        items: [for (final e in options.entries) DropdownMenuItem(value: e.key, child: Text(e.value))],
        onChanged: (_) {},
        onSaved: (v) => save(v!),
      );

  @override
  Widget build(BuildContext context) {
    final text = Theme.of(context).textTheme;
    final info = widget.data.info;
    const gap = SizedBox(height: 14);
    return Form(
      key: _form,
      child: SingleChildScrollView(
        padding: const EdgeInsets.fromLTRB(18, 18, 18, 36),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Text('Günlük hedefin $_target kcal', style: text.headlineMedium),
            if (_note != null) ...[gap, Note(_note!)],
            const SizedBox(height: 20),
            Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Expanded(child: _number('Yaş', _p.age.toDouble(), 13, 120, (v) => _p.age = v.round())),
                const SizedBox(width: 10),
                Expanded(child: _number('Boy (cm)', _p.heightCm, 100, 250, (v) => _p.heightCm = v)),
                const SizedBox(width: 10),
                Expanded(child: _number('Kilo (kg)', _p.weightKg, 25, 400, (v) => _p.weightKg = v)),
              ],
            ),
            gap,
            _choice('Cinsiyet', _p.gender, const {'Male': 'Erkek', 'Female': 'Kadın'}, (v) => _p.gender = v),
            gap,
            _choice('Hareket düzeyi', _p.activityLevel, const {
              'sedentary': 'Çoğunlukla oturuyorum',
              'light': 'Haftada 1-3 gün hareket',
              'moderate': 'Haftada 3-5 gün spor',
              'active': 'Haftada 6-7 gün spor',
              'athlete': 'Ağır antrenman',
            }, (v) => _p.activityLevel = v),
            gap,
            _choice('Hedef', _p.goal, const {
              'Maintain': 'Kilomu korumak',
              'Lose': 'Kilo vermek',
              'Gain': 'Kilo almak',
            }, (v) => _p.goal = v),
            gap,
            _choice('Beslenme biçimi', _p.diet, {
              for (final d in widget.data.diets) d.value: d.label,
            }, (v) => _p.diet = v),
            gap,
            _number('Evde kaç kişi yiyor', _p.householdSize.toDouble(), 1, 12, (v) => _p.householdSize = v.round()),
            const SizedBox(height: 26),
            Text('Alerjen grupları', style: text.titleLarge),
            const SizedBox(height: 4),
            Text('Bu grupları içeren tarifler önerilmez ve plana eklenmez.', style: text.bodySmall),
            const SizedBox(height: 8),
            Wrap(
              spacing: 8,
              runSpacing: 4,
              children: [
                for (final a in widget.data.allergens)
                  FilterChip(
                    label: Text(a.label),
                    selected: _p.allergenGroups.contains(a.value),
                    labelStyle: TextStyle(
                      fontFamily: 'SofiaSans',
                      color: _p.allergenGroups.contains(a.value) ? Colors.white : null,
                    ),
                    onSelected: (on) =>
                        setState(() => on ? _p.allergenGroups.add(a.value) : _p.allergenGroups.remove(a.value)),
                  ),
              ],
            ),
            const SizedBox(height: 18),
            BusyButton(label: 'Kaydet', onPressed: _save),
            const SizedBox(height: 26),
            for (final (kind, title, list) in [
              ('allergies', 'Alerjim olan diğer malzemeler', info.allergies),
              ('dislikes', 'Sevmediklerim', info.dislikes),
            ]) ...[
              const Divider(),
              ListTile(
                contentPadding: EdgeInsets.zero,
                title: Text(title, style: text.titleMedium),
                subtitle: Text(list.isEmpty ? 'Henüz eklenmedi' : list.map((i) => i.name).join(', ')),
                trailing: const Icon(Icons.chevron_right),
                onTap: () => _editFood(kind, title, list),
              ),
            ],
          ],
        ),
      ),
    );
  }
}
