dotnet test --project tests/GymBooking.Domain.Tests/GymBooking.Domain.Tests.csproj \
  --coverage --coverage-output-format cobertura --coverage-output domain.cobertura.xml
python3 tools/coverage-gate.py "$(find . -name domain.cobertura.xml | head -n 1)" GymBooking.Domain 80
# GymBooking.Domain: рядки 86.1%, розгалуження 75.0%, поріг для рядків 80% — OK
