# 🤝 Contributing to EchoSense

Thank you for your interest in contributing to EchoSense! This document provides guidelines and instructions for contributing to the project.

---

## 🌟 Ways to Contribute

### **1. Report Bugs** 🐛
Found a bug? Help us squash it!
- Check [existing issues](https://github.com/yourusername/echosense/issues) first
- Use the bug report template
- Provide detailed reproduction steps
- Include system information (OS, .NET version, Python version)

### **2. Suggest Features** 💡
Have an idea to improve EchoSense?
- Check [existing feature requests](https://github.com/yourusername/echosense/issues?q=label%3Aenhancement)
- Use the feature request template
- Explain the use case and benefits
- Consider implementation complexity

### **3. Improve Documentation** 📝
Documentation is crucial for governmental projects!
- Fix typos and clarify confusing sections
- Add missing examples
- Translate to other languages
- Create tutorials and guides

### **4. Submit Code** 💻
Ready to contribute code? Awesome!
- Fork the repository
- Create a feature branch
- Write clean, tested code
- Submit a pull request

---

## 🚀 Getting Started

### **Prerequisites**
- Read the [Setup Guide](docs/SETUP.md)
- Familiarize yourself with the [Architecture](docs/ARCHITECTURE.md)
- Review the [Code of Conduct](#code-of-conduct)

### **Development Environment**
```powershell
# 1. Fork and clone
git clone https://github.com/YOUR_USERNAME/echosense.git
cd echosense

# 2. Setup development environment
# Follow docs/SETUP.md

# 3. Create a branch
git checkout -b feature/your-feature-name
```

---

## 📋 Development Guidelines

### **Code Style**

**C# (.NET)**
- Follow [Microsoft C# Coding Conventions](https://docs.microsoft.com/en-us/dotnet/csharp/fundamentals/coding-style/coding-conventions)
- Use meaningful variable names
- Write XML documentation for public APIs
- Keep methods small and focused

**Python**
- Follow [PEP 8](https://pep8.org/)
- Use type hints
- Write docstrings for functions
- Keep functions under 50 lines

**Blazor/Razor**
- Separate logic from markup when possible
- Use code-behind for complex components
- Follow component naming conventions

### **Naming Conventions**

**C#:**
```csharp
// Classes: PascalCase
public class AudioAnalysisService { }

// Methods: PascalCase
public async Task UploadAndAnalyzeAsync() { }

// Private fields: _camelCase
private readonly HttpClient _httpClient;

// Properties: PascalCase
public string FileName { get; set; }

// Constants: PascalCase
private const int MaxFileSizeBytes = 50_000_000;
```

**Python:**
```python
# Functions: snake_case
def classify_audio(file_path: str) -> dict:
    pass

# Classes: PascalCase
class AudioClassifier:
    pass

# Constants: UPPER_SNAKE_CASE
MAX_FILE_SIZE_MB = 50
```

### **Git Commit Messages**

Follow [Conventional Commits](https://www.conventionalcommits.org/):

```
<type>(<scope>): <subject>

<body>

<footer>
```

**Types:**
- `feat`: New feature
- `fix`: Bug fix
- `docs`: Documentation changes
- `style`: Code style changes (formatting)
- `refactor`: Code refactoring
- `test`: Adding/updating tests
- `chore`: Maintenance tasks

**Examples:**
```
feat(audio): Add support for FLAC audio format

- Updated AudioAnalysisService to accept FLAC files
- Added FLAC MIME type validation
- Updated file upload UI to show FLAC in supported formats

Closes #123
```

```
fix(api): Resolve null reference in ML service call

The ML service endpoint was returning null when the service
was unavailable, causing unhandled exceptions.

- Added null check before deserialization
- Return 503 Service Unavailable instead of 500
- Added error logging for debugging

Fixes #456
```

---

## ✅ Pull Request Process

### **Before Submitting**

1. **Update your branch:**
   ```powershell
   git checkout main
   git pull upstream main
   git checkout feature/your-feature-name
   git rebase main
   ```

2. **Run tests:**
   ```powershell
   # .NET tests
   dotnet test
   
   # Python tests
   cd src/EchoSense.ML
   pytest
   ```

3. **Check code quality:**
   ```powershell
   # .NET - ensure no warnings
   dotnet build
   
   # Python - check formatting
   black src/EchoSense.ML --check
   flake8 src/EchoSense.ML
   ```

4. **Update documentation:**
   - Add/update XML comments
   - Update README if needed
   - Add examples for new features

### **Submitting the PR**

1. **Push your branch:**
   ```powershell
   git push origin feature/your-feature-name
   ```

2. **Create Pull Request on GitHub:**
   - Use descriptive title
   - Fill out the PR template completely
   - Link related issues
   - Add screenshots for UI changes

3. **PR Checklist:**
   - [ ] Code follows style guidelines
   - [ ] Self-review completed
   - [ ] Comments added for complex logic
   - [ ] Documentation updated
   - [ ] Tests added/updated
   - [ ] All tests passing
   - [ ] No new warnings
   - [ ] GDPR compliance verified (if applicable)

### **Review Process**

- Maintainers will review within 7 days
- Address feedback promptly
- Keep discussions professional and constructive
- Be patient - this is a volunteer project!

### **After Merge**

- Delete your feature branch
- Update your local main branch
- Celebrate! 🎉

---

## 🧪 Testing Guidelines

### **Unit Tests**

**Required for:**
- All business logic
- Service methods
- Validation logic
- Data transformations

**C# Example:**
```csharp
[Fact]
public async Task UploadAndAnalyzeAsync_WithValidFile_ReturnsAnalysis()
{
    // Arrange
    var service = new AudioAnalysisService(/*...*/);
    var audioStream = CreateTestAudioStream();
    
    // Act
    var result = await service.UploadAndAnalyzeAsync(
        userId, audioStream, "test.wav", "audio/wav");
    
    // Assert
    Assert.NotNull(result);
    Assert.NotNull(result.MlResult);
}
```

**Python Example:**
```python
def test_classify_audio_returns_valid_result():
    # Arrange
    classifier = AudioClassifier()
    audio_path = "tests/fixtures/sample.wav"
    
    # Act
    result = classifier.classify(audio_path)
    
    # Assert
    assert result is not None
    assert "noise_type" in result
    assert 0 <= result["confidence"] <= 1
```

### **Integration Tests**

Test complete workflows:
- Audio upload → ML classification → AI analysis
- User registration → Login → Upload
- Report generation end-to-end

### **Test Coverage**

- Aim for **80%+ code coverage**
- Focus on critical paths first
- Don't sacrifice quality for coverage

---

## 🔒 Security & Privacy

### **GDPR Compliance**

When handling user data:
- ✅ Minimize data collection
- ✅ Obtain explicit consent
- ✅ Implement data deletion
- ✅ Use encryption
- ✅ Log data access

### **Security Checklist**

- [ ] No secrets in code
- [ ] Input validation on all endpoints
- [ ] SQL injection prevention (use EF Core properly)
- [ ] XSS prevention (Blazor handles this)
- [ ] CSRF tokens (Blazor handles this)
- [ ] Rate limiting on expensive operations
- [ ] Proper error handling (don't leak info)

### **Reporting Vulnerabilities**

**DO NOT** open public issues for security vulnerabilities!

Instead:
1. Email: security@echosense.de *(coming soon)*
2. Use GitHub Security Advisories
3. Provide detailed reproduction steps
4. Allow 90 days for fix before disclosure

---

## 🌍 Translation & Localization

Help make EchoSense accessible to more users!

### **Current Languages**
- 🇩🇪 German (primary)
- 🇬🇧 English (secondary)

### **Adding a New Language**

1. **Copy resource files:**
   ```
   src/EchoSense.BlazorApp/Resources/
   ├── Strings.resx (English)
   ├── Strings.de.resx (German)
   └── Strings.XX.resx (Your language)
   ```

2. **Translate strings:**
   - Keep placeholders intact: `{0}`, `{1}`
   - Maintain tone (professional, helpful)
   - Consider legal terminology accuracy

3. **Test thoroughly:**
   - Check UI layout (some languages are longer)
   - Verify legal guidance makes sense
   - Get native speaker review

---

## 📦 Project Structure

```
echosense/
├── .github/               # GitHub templates and workflows
├── docs/                  # Documentation
│   ├── SETUP.md
│   ├── ARCHITECTURE.md
│   ├── API.md
│   └── DEPLOYMENT.md
├── src/
│   ├── EchoSense.Api/              # ASP.NET Core API
│   │   ├── Controllers/            # API endpoints
│   │   ├── Services/               # Business logic
│   │   └── Migrations/             # EF Core migrations
│   ├── EchoSense.BlazorApp/        # Blazor frontend
│   │   ├── Components/             # Blazor components
│   │   └── Pages/                  # Razor pages
│   ├── EchoSense.Shared/           # Shared models & DTOs
│   │   ├── Models/                 # Database models
│   │   └── DTOs/                   # Data transfer objects
│   ├── EchoSense.ML/               # Python ML service
│   │   ├── main_demo.py            # Demo service
│   │   └── legal_assistant.py      # Legal AI
│   └── EchoSense.Mobile/           # .NET MAUI (future)
├── tests/                 # Test projects
├── appsettings.example.json
├── .env.example
├── .gitignore
├── LICENSE
├── README.md
└── CONTRIBUTING.md
```

---

## 🎯 Feature Development Workflow

### **Example: Adding PDF Report Generation**

1. **Create issue:**
   - Title: "Add PDF report generation"
   - Label: `enhancement`
   - Describe requirements

2. **Design:**
   - Sketch the PDF layout
   - List required data
   - Consider localization

3. **Implement:**
   ```powershell
   git checkout -b feature/pdf-reports
   ```

4. **Add tests:**
   ```csharp
   [Fact]
   public async Task GenerateReport_CreatesValidPdf() { }
   ```

5. **Update docs:**
   - API.md (new endpoint)
   - README.md (feature mention)

6. **Submit PR:**
   - Link to original issue
   - Include sample PDF
   - Request review

---

## 🏆 Recognition

Contributors will be recognized in:
- GitHub Contributors page
- README.md Acknowledgments section
- Release notes

Significant contributions may lead to:
- Maintainer status
- Project governance participation
- Conference talk opportunities

---

## 📞 Questions?

- **General Questions:** [GitHub Discussions](https://github.com/yourusername/echosense/discussions)
- **Bug Reports:** [GitHub Issues](https://github.com/yourusername/echosense/issues)
- **Feature Requests:** [GitHub Issues](https://github.com/yourusername/echosense/issues)
- **Security:** security@echosense.de *(coming soon)*

---

## 📜 Code of Conduct

### **Our Pledge**

We pledge to make participation in EchoSense a harassment-free experience for everyone, regardless of age, body size, disability, ethnicity, gender identity, experience level, nationality, personal appearance, race, religion, or sexual identity.

### **Our Standards**

**Positive behavior:**
- ✅ Using welcoming and inclusive language
- ✅ Being respectful of differing viewpoints
- ✅ Gracefully accepting constructive criticism
- ✅ Focusing on what's best for the community
- ✅ Showing empathy towards others

**Unacceptable behavior:**
- ❌ Trolling, insulting/derogatory comments, personal attacks
- ❌ Public or private harassment
- ❌ Publishing others' private information
- ❌ Other conduct inappropriate in a professional setting

### **Enforcement**

Instances of unacceptable behavior may be reported to project maintainers. All complaints will be reviewed and investigated promptly and fairly.

---

## 🙏 Thank You!

Thank you for taking the time to contribute to EchoSense. Your efforts help make Berlin (and other cities!) quieter and more livable for everyone.

**Happy Contributing! 🎉**

---

*Last updated: November 3, 2025*
