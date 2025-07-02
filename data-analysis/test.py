import sys, site, scipy, statsmodels, pathlib
print("Python exe :", sys.executable)
print("site-pkgs  :", next(p for p in site.getsitepackages() if "site-packages" in p))
print("SciPy      :", scipy.__version__)
print("Statsmodels:", statsmodels.__version__)