FROM python:3.11-slim

WORKDIR /app

# Install Flask
RUN pip install --no-cache-dir flask

# Copy the Flutter web build
COPY build/web /app/static

# Create server.py
COPY server.py /app/

EXPOSE 8080

CMD ["python", "server.py"]
