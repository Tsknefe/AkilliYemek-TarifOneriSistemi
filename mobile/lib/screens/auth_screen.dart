import 'package:flutter/material.dart';

import '../widgets.dart';

class AuthScreen extends StatefulWidget {
  const AuthScreen({super.key, required this.onSignedIn});
  final VoidCallback onSignedIn;

  @override
  State<AuthScreen> createState() => _AuthScreenState();
}

class _AuthScreenState extends State<AuthScreen> {
  final _form = GlobalKey<FormState>();
  final _email = TextEditingController();
  final _password = TextEditingController();
  bool _isNew = false;

  @override
  void dispose() {
    _email.dispose();
    _password.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    if (!_form.currentState!.validate()) return;
    final api = ApiScope.of(context);
    final email = _email.text.trim();
    if (_isNew) {
      await api.register(email, _password.text);
    } else {
      await api.signIn(email, _password.text);
    }
    widget.onSignedIn();
  }

  @override
  Widget build(BuildContext context) {
    final text = Theme.of(context).textTheme;
    return Scaffold(
      body: SafeArea(
        child: Center(
          child: SingleChildScrollView(
            padding: const EdgeInsets.all(24),
            child: ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 440),
              child: Form(
                key: _form,
                child: AutofillGroup(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      Align(
                        alignment: Alignment.centerLeft,
                        child: Image.asset('assets/images/logo.png', height: 72, semanticLabel: 'Porsiyon'),
                      ),
                      const SizedBox(height: 32),
                      Text(_isNew ? 'Hesap oluştur' : 'Evde ne var?\nTepsini kuralım.', style: text.headlineLarge),
                      const SizedBox(height: 24),
                      TextFormField(
                        controller: _email,
                        decoration: const InputDecoration(labelText: 'E-posta'),
                        keyboardType: TextInputType.emailAddress,
                        autofillHints: const [AutofillHints.email],
                        textInputAction: TextInputAction.next,
                        validator: (v) => (v ?? '').contains('@') ? null : 'Geçerli bir e-posta gir',
                      ),
                      const SizedBox(height: 14),
                      TextFormField(
                        controller: _password,
                        decoration: InputDecoration(
                          labelText: 'Şifre',
                          helperText: _isNew ? 'En az 8 karakter; büyük harf, küçük harf ve rakam' : null,
                          helperMaxLines: 2,
                        ),
                        obscureText: true,
                        autofillHints: [_isNew ? AutofillHints.newPassword : AutofillHints.password],
                        validator: (v) => (v ?? '').length < (_isNew ? 8 : 1)
                            ? (_isNew ? 'Şifre en az 8 karakter olmalı' : 'Şifre gir')
                            : null,
                      ),
                      const SizedBox(height: 20),
                      BusyButton(label: _isNew ? 'Hesap oluştur' : 'Giriş yap', onPressed: _submit),
                      TextButton(
                        onPressed: () => setState(() => _isNew = !_isNew),
                        child: Text(_isNew ? 'Zaten hesabım var' : 'Hesap oluştur'),
                      ),
                    ],
                  ),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}
