typedef Json = Map<String, dynamic>;

List<T> _list<T>(dynamic value, T Function(Json) map) =>
    (value as List? ?? const []).map((e) => map(e as Json)).toList();

List<String> _strings(dynamic value) => (value as List? ?? const []).cast<String>().toList();

class Ingredient {
  const Ingredient(this.id, this.name, this.aisle);
  Ingredient.fromJson(Json j) : this(j['id'] as int, j['name'] as String, j['aisle'] as String? ?? 'Diğer');

  final int id;
  final String name;
  final String aisle;
}

class RecipeCard {
  RecipeCard.fromJson(Json j)
    : id = j['id'] as int,
      title = j['title'] as String,
      description = j['description'] as String?,
      imageUrl = j['imageUrl'] as String?,
      minutes = j['minutes'] as int,
      servings = j['servings'] as int,
      diet = j['diet'] as String,
      calories = j['calories'] as int?;

  final int id;
  final String title;
  final String? description;
  final String? imageUrl;
  final int minutes;
  final int servings;
  final String diet;
  final int? calories;

  String get facts => ['$minutes dk', if (calories != null) '$calories kcal', if (diet != 'Normal') diet].join('   ');
}

class RecipeIngredient {
  RecipeIngredient.fromJson(Json j)
    : ingredientId = j['ingredientId'] as int,
      name = j['name'] as String,
      amount = (j['amount'] as num).toDouble(),
      unit = j['unit'] as String;

  final int ingredientId;
  final String name;
  final double amount;
  final String unit;

  String get text => '${formatNumber(amount)} $unit';
}

class Nutrition {
  Nutrition.fromJson(Json j)
    : calories = j['calories'] as int,
      protein = (j['protein'] as num).toDouble(),
      fat = (j['fat'] as num).toDouble(),
      carbs = (j['carbs'] as num).toDouble(),
      reliable = j['reliable'] as bool;

  final int calories;
  final double protein;
  final double fat;
  final double carbs;
  final bool reliable;
}

class RecipeDetail {
  RecipeDetail.fromJson(Json j)
    : recipe = RecipeCard.fromJson(j['recipe'] as Json),
      ingredients = _list(j['ingredients'], RecipeIngredient.fromJson),
      steps = _strings(j['steps']),
      tips = _strings(j['tips']),
      nutrition = j['perServing'] == null ? null : Nutrition.fromJson(j['perServing'] as Json),
      allergens = _strings(j['allergens']),
      allergensComplete = j['allergensComplete'] as bool,
      isFavorite = j['isFavorite'] as bool,
      myRating = j['myRating'] as int?,
      warning = j['warning'] as String?;

  final RecipeCard recipe;
  final List<RecipeIngredient> ingredients;
  final List<String> steps;
  final List<String> tips;
  final Nutrition? nutrition;
  final List<String> allergens;
  final bool allergensComplete;
  final bool isFavorite;
  final int? myRating;
  final String? warning;
}

class Recommendation {
  Recommendation.fromJson(Json j)
    : recipe = RecipeCard.fromJson(j['recipe'] as Json),
      percent = j['percent'] as int,
      reasons = _strings(j['reasons']),
      missing = _strings(j['missing']);

  final RecipeCard recipe;
  final int percent;
  final List<String> reasons;
  final List<String> missing;
}

class RecommendationSet {
  RecommendationSet.fromJson(Json j)
    : items = _list(j['items'], Recommendation.fromJson),
      excluded = j['excludedForSafety'] as int;

  final List<Recommendation> items;
  final int excluded;
}

class AssistantResult {
  AssistantResult.fromJson(Json j)
    : ingredients = _list(j['ingredients'], (e) => Ingredient(e['id'] as int, e['name'] as String, '')),
      excluded = _list(j['excluded'], (e) => Ingredient(e['id'] as int, e['name'] as String, '')),
      unknown = _strings(j['unknown']),
      maxMinutes = j['maxMinutes'] as int?,
      calories = (j['caloriesPerServing'] as num?)?.toDouble(),
      meal = j['meal'] as String?,
      diet = j['diet'] as String?;

  final List<Ingredient> ingredients;
  final List<Ingredient> excluded;
  final List<String> unknown;
  final int? maxMinutes;
  final double? calories;
  final String? meal;
  final String? diet;
}

class Substitute {
  Substitute.fromJson(Json j) : name = j['name'] as String, amount = j['amount'] as String, note = j['note'] as String;

  final String name;
  final String amount;
  final String note;
}

class SubstituteResult {
  SubstituteResult.fromJson(Json j)
    : items = _list(j['items'], Substitute.fromJson),
      rejected = j['rejected'] as int,
      usedAi = j['usedAi'] as bool;

  final List<Substitute> items;
  final int rejected;
  final bool usedAi;
}

class PlanSummary {
  PlanSummary.fromJson(Json j)
    : id = j['id'] as int,
      startDate = DateTime.parse(j['startDate'] as String),
      persons = j['persons'] as int;

  final int id;
  final DateTime startDate;
  final int persons;
}

class PlanMeal {
  PlanMeal.fromJson(Json j)
    : itemId = j['itemId'] as int,
      meal = j['meal'] as String,
      recipeId = j['recipeId'] as int,
      title = j['title'] as String,
      imageUrl = j['imageUrl'] as String?,
      portions = (j['portions'] as num).toDouble(),
      calories = j['calories'] as int?;

  final int itemId;
  final String meal;
  final int recipeId;
  final String title;
  final String? imageUrl;
  final double portions;
  final int? calories;

  String get facts =>
      [if (calories != null) '$calories kcal', if (portions != 1) '${formatNumber(portions)} porsiyon'].join(', ');
}

class PlanDay {
  PlanDay.fromJson(Json j)
    : date = DateTime.parse(j['date'] as String),
      calories = j['calories'] as int,
      meals = _list(j['meals'], PlanMeal.fromJson);

  final DateTime date;
  final int calories;
  final List<PlanMeal> meals;
}

class Plan {
  Plan.fromJson(Json j)
    : id = j['id'] as int,
      startDate = DateTime.parse(j['startDate'] as String),
      persons = j['persons'] as int,
      targetCalories = j['targetCalories'] as int,
      days = _list(j['days'], PlanDay.fromJson);

  final int id;
  final DateTime startDate;
  final int persons;
  final int targetCalories;
  final List<PlanDay> days;
}

class ShoppingItem {
  ShoppingItem.fromJson(Json j)
    : ingredientId = j['ingredientId'] as int,
      name = j['name'] as String,
      aisle = j['aisle'] as String,
      amount = j['amount'] as String,
      bestPrice = j['bestPrice'] as String?,
      offers = _list(j['offers'], Offer.fromJson),
      packAmount = (j['packAmount'] as num).toDouble(),
      packUnit = j['packUnit'] as String;

  final int ingredientId;
  final String name;
  final String aisle;
  final String amount;
  final String? bestPrice;
  final List<Offer> offers;
  final double packAmount;
  final String packUnit;
}

class Offer {
  Offer.fromJson(Json j)
    : market = j['market'] as String,
      cost = (j['cost'] as num).toDouble();

  final String market;
  final double cost;
}

class Option {
  Option.fromJson(Json j) : value = j['value'] as String, label = j['label'] as String;

  final String value;
  final String label;
}

class Profile {
  Profile.fromJson(Json j)
    : age = j['age'] as int,
      heightCm = (j['heightCm'] as num).toDouble(),
      weightKg = (j['weightKg'] as num).toDouble(),
      gender = j['gender'] as String,
      activityLevel = j['activityLevel'] as String,
      goal = j['goal'] as String,
      diet = j['diet'] as String,
      householdSize = j['householdSize'] as int,
      allergenGroups = _strings(j['allergenGroups']).toSet();

  int age;
  double heightCm;
  double weightKg;
  String gender;
  String activityLevel;
  String goal;
  String diet;
  int householdSize;
  Set<String> allergenGroups;

  Json toJson() => {
    'age': age,
    'heightCm': heightCm,
    'weightKg': weightKg,
    'gender': gender,
    'activityLevel': activityLevel,
    'goal': goal,
    'diet': diet,
    'householdSize': householdSize,
    'allergenGroups': allergenGroups.toList(),
  };
}

class ProfileInfo {
  ProfileInfo.fromJson(Json j)
    : profile = Profile.fromJson(j['profile'] as Json),
      target = j['target'] as int,
      note = j['note'] as String?,
      allergies = _list(j['allergies'], Ingredient.fromJson),
      dislikes = _list(j['dislikes'], Ingredient.fromJson);

  final Profile profile;
  final int target;
  final String? note;
  final List<Ingredient> allergies;
  final List<Ingredient> dislikes;
}

String formatNumber(double v) {
  final text = v.toStringAsFixed(2).replaceFirst(RegExp(r'\.?0+$'), '');
  return text.replaceFirst('.', ',');
}

double? parseNumber(String text) => double.tryParse(text.trim().replaceFirst(',', '.'));

const _days = ['Pazartesi', 'Salı', 'Çarşamba', 'Perşembe', 'Cuma', 'Cumartesi', 'Pazar'];
const _months = [
  'Ocak',
  'Şubat',
  'Mart',
  'Nisan',
  'Mayıs',
  'Haziran',
  'Temmuz',
  'Ağustos',
  'Eylül',
  'Ekim',
  'Kasım',
  'Aralık',
];

String dayName(DateTime d) => _days[d.weekday - 1];
String dayMonth(DateTime d) => '${d.day} ${_months[d.month - 1]}';

String foldTr(String s) {
  const map = {'ı': 'i', 'ş': 's', 'ğ': 'g', 'ç': 'c', 'ö': 'o', 'ü': 'u', 'â': 'a', 'î': 'i'};
  final lower = s.replaceAll('İ', 'i').replaceAll('I', 'ı').toLowerCase();
  return lower.split('').map((c) => map[c] ?? c).join();
}
