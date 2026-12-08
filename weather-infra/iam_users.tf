resource "aws_iam_user" "app_iam_user" {
  name = "weather_iam_user"
  path = "/system/"
}

resource "aws_iam_access_key" "app_access_key" {
  user = aws_iam_user.app_iam_user.name
}

resource "aws_iam_user_policy" "lb_ro" {
  name = "weather_iam_user_policy"
  user = aws_iam_user.app_iam_user.name

  # Only what the application does. DynamoDBContext (weather-repository) calls DescribeTable to load each
  # table's key schema before its first GetItem (LoadAsync) or write (SaveAsync); SaveAsync writes with
  # UpdateItem, and PutItem is kept alongside it as the equivalent single-item write. Only the city
  # cache in the weather table is written - EmailCode and Music are read-only.
  policy = jsonencode({
    Version = "2012-10-17"
    Statement = [
      {
        Action = [
          "dynamodb:DescribeTable",
          "dynamodb:GetItem",
          "dynamodb:PutItem",
          "dynamodb:UpdateItem"
        ]
        Effect   = "Allow"
        Resource = aws_dynamodb_table.basic_dynamodb_table.arn
      },
      {
        Action = [
          "dynamodb:DescribeTable",
          "dynamodb:GetItem"
        ]
        Effect = "Allow"
        Resource = [
          aws_dynamodb_table.email_code.arn,
          aws_dynamodb_table.music.arn
        ]
      },
      {
        # SecretService reads the weather_secrets SecureString with decryption. It uses the AWS-managed
        # aws/ssm key, whose key policy already allows decryption through SSM, so no kms action is needed.
        Action   = ["ssm:GetParameter"]
        Effect   = "Allow"
        Resource = aws_ssm_parameter.app_secret.arn
      },
    ]
  })
}